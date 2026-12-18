/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { describe, it } from 'node:test';
import assert from 'node:assert/strict';
import { addDays, DomainError, roundHalfUp } from '../src/shared/common.ts';
import {
  computeLine, documentTotals, lineViolations, takeNumber, findGaps, signableFields, chainHash,
  creditableRemaining, batchesForSubmission, centsToDecimal, type Series,
} from '../src/fss/invoicing.ts';
import { creditSaleViolations, allocateFifo, aging, availableCredit, type Buyer, type OpenItem } from '../src/fss/credit.ts';
import { movementViolations, priceViolations, closeCash } from '../src/fss/dock.ts';
import { submitViolations, move, pay, requiredApprovers, toAoa, type Expense } from '../src/ems/expenses.ts';
import { splitByPoints, inss, netPay, irtTable } from '../src/ems/remuneration.ts';
import { cpue, margin, costPerKg, dso, kpiState, fuelPerTonne } from '../src/emd/kpi.ts';
import { merge, OutboxQueue } from '../src/shared/sync.ts';

const TODAY = new Date('2026-10-19T09:00:00Z');
const ids = (v: { ruleId: string }[]) => v.map((x) => x.ruleId);

describe('FSS — Linhas, totais e documentos', () => {
  it('linha de 4 caixas a 25 000 Kz com IVA 14%', () => {
    const l = computeLine({ quantity: 4, unitPriceBase: 2_500_000, discount: 0, taxPercent: 14, taxCode: 'NOR' });
    assert.deepEqual(l, { unitPrice: 2_500_000, netAmount: 10_000_000, taxAmount: 1_400_000 });
  });
  it('desconto reduz a base tributável', () => {
    const l = computeLine({ quantity: 3, unitPriceBase: 1_000_000, discount: 300_000, taxPercent: 14, taxCode: 'NOR' });
    assert.equal(l.netAmount, 2_700_000);
    assert.equal(l.taxAmount, 378_000);
  });
  it('linha isenta não tem imposto e exige motivo (FSSR-013)', () => {
    const input = { quantity: 1, unitPriceBase: 1000, discount: 0, taxPercent: 0, taxCode: 'ISE' as const };
    assert.equal(computeLine(input).taxAmount, 0);
    assert.deepEqual(ids(lineViolations(input)), ['FSSR-013']);
    assert.deepEqual(lineViolations({ ...input, exemptionCode: 'M00' }), []);
  });
  it('rejeita quantidades e descontos inválidos', () => {
    assert.throws(() => computeLine({ quantity: 0, unitPriceBase: 1, discount: 0, taxPercent: 14, taxCode: 'NOR' }));
    assert.throws(() => computeLine({ quantity: 1, unitPriceBase: 100, discount: 101, taxPercent: 14, taxCode: 'NOR' }));
  });
  it('totais do documento: bruto = líquido + imposto', () => {
    const t = documentTotals([computeLine({ quantity: 4, unitPriceBase: 2_500_000, discount: 0, taxPercent: 14, taxCode: 'NOR' }), computeLine({ quantity: 1, unitPriceBase: 12345, discount: 0, taxPercent: 14, taxCode: 'NOR' })]);
    assert.equal(t.grossTotal, t.netTotal + t.taxPayable);
    assert.equal(t.taxPayable, 1_400_000 + 1729);
  });
  it('numeração sem falhas por série (FSSR-004)', () => {
    let s: Series = { code: 'HGPOS1FR2026', docType: 'FR', status: 'ACTIVE', nextNo: 1, lastNo: 2, deviceId: 'pos1' };
    const a = takeNumber(s, 'FR', 'pos1'); s = a.series;
    const b = takeNumber(s, 'FR', 'pos1'); s = b.series;
    assert.deepEqual([a.number, b.number], [1, 2]);
    assert.equal(s.status, 'EXHAUSTED');
    assert.throws(() => takeNumber(s, 'FR', 'pos1'), /não está ativa/);
  });
  it('série de outro dispositivo ou tipo é recusada', () => {
    const s: Series = { code: 'S', docType: 'FR', status: 'ACTIVE', nextNo: 1, deviceId: 'pos1' };
    assert.throws(() => takeNumber(s, 'FR', 'pos2'), /outro dispositivo/);
    assert.throws(() => takeNumber(s, 'FT', 'pos1'), /tipo/);
  });
  it('deteção de falhas em lotes recebidos offline', () => {
    assert.deepEqual(findGaps([5, 6, 8], 5), [7]);
    assert.deepEqual(findGaps([1, 2, 3], 1), []);
    assert.deepEqual(findGaps([3], 1), [1, 2]);
  });
  it('campos assinados seguem a especificação AGT e usam NIF genérico', () => {
    const f = signableFields({ documentNo: 'FR S/1', taxId: '5000000001', type: 'FR', date: '2026-10-19', customerName: 'Consumidor final', totals: { netTotal: 10_000_000, taxPayable: 1_400_000, grossTotal: 11_400_000 } });
    assert.deepEqual(Object.keys(f), ['documentNo', 'taxRegistrationNumber', 'documentType', 'documentDate', 'customerTaxID', 'customerCountry', 'companyName', 'documentTotals']);
    assert.equal(f.customerTaxID, '999999999');
    assert.equal(f.documentTotals.grossTotal, '114000.00');
    assert.equal(centsToDecimal(5), '0.05');
  });
  it('cadeia de integridade muda se o documento for adulterado', async () => {
    const base = signableFields({ documentNo: 'FR S/1', taxId: '1', type: 'FR', date: '2026-10-19', customerName: 'A', totals: { netTotal: 100, taxPayable: 14, grossTotal: 114 } });
    const h1 = await chainHash('', base);
    const h2 = await chainHash('', { ...base, companyName: 'B' });
    assert.match(h1, /^[0-9a-f]{64}$/);
    assert.notEqual(h1, h2);
    assert.equal(h1, await chainHash('', base));
  });
  it('nota de crédito limitada ao remanescente (FSSR-008)', () => {
    assert.equal(creditableRemaining(10_000, [3000, 2000]), 5000);
  });
  it('lotes de até 30 documentos para a AGT', () => {
    const b = batchesForSubmission(Array.from({ length: 65 }, (_, i) => i));
    assert.deepEqual(b.map((x) => x.length), [30, 30, 5]);
  });
});

describe('FSS — Crédito e conta corrente', () => {
  const buyer: Buyer = { uid: 'b2', creditAuthorized: true, creditLimit: 10_000_000, status: 'ACTIVE', taxId: '000123456LA041' };
  const item = (uid: string, open: number, dueOffset: number): OpenItem => ({ documentUid: uid, documentDate: addDays(TODAY, dueOffset - 7), dueDate: addDays(TODAY, dueOffset), open });
  it('venda dentro do limite', () => {
    assert.deepEqual(creditSaleViolations(buyer, [item('a', 7_980_000, 3)], 1_000_000, TODAY), []);
  });
  it('FSSR-001: não autorizado', () => {
    assert.ok(ids(creditSaleViolations({ ...buyer, creditAuthorized: false }, [], 100, TODAY)).includes('FSSR-001'));
  });
  it('FSSR-002: limite excedido', () => {
    assert.deepEqual(ids(creditSaleViolations(buyer, [item('a', 7_980_000, 3)], 2_280_000, TODAY)), ['FSSR-002']);
  });
  it('FSSR-003: vencidas há mais de 15 dias', () => {
    assert.deepEqual(ids(creditSaleViolations(buyer, [item('a', 1000, -16)], 100, TODAY)), ['FSSR-003']);
    assert.deepEqual(creditSaleViolations(buyer, [item('a', 1000, -15)], 100, TODAY), []);
  });
  it('FSSR-012: crédito exige identificação', () => {
    assert.deepEqual(ids(creditSaleViolations({ ...buyer, taxId: undefined }, [], 100, TODAY)), ['FSSR-012']);
  });
  it('imputação FIFO (FSSR-009) com excedente', () => {
    const r = allocateFifo(9_000, [item('novo', 5000, 5), item('antigo', 6000, -2)]);
    assert.deepEqual(r.allocations, [{ documentUid: 'antigo', amount: 6000 }, { documentUid: 'novo', amount: 3000 }]);
    assert.equal(r.unallocated, 0);
    assert.equal(allocateFifo(12_000, [item('x', 5000, 1)]).unallocated, 7000);
  });
  it('aging por intervalos', () => {
    const a = aging([item('a', 100, 3), item('b', 200, -10), item('c', 300, -45), item('d', 400, -100)], TODAY);
    assert.deepEqual(a, { notDue: 100, d1_30: 200, d31_60: 300, d61_90: 0, d90plus: 400, total: 1000 });
    assert.equal(availableCredit(buyer, [item('a', 4_000_000, 3)]), 6_000_000);
  });
});

describe('FSS — Doca e caixa', () => {
  it('FSSR-007: saídas não excedem o desembarcado', () => {
    assert.deepEqual(movementViolations(100, 60, 40), []);
    assert.deepEqual(ids(movementViolations(100, 60, 41)), ['FSSR-007']);
  });
  it('FSSR-006: preço abaixo do mínimo exige supervisor', () => {
    assert.deepEqual(ids(priceViolations(2_000_000, 2_200_000, false)), ['FSSR-006']);
    assert.deepEqual(priceViolations(2_000_000, 2_200_000, true), []);
  });
  it('FSSR-011: fecho de caixa com tolerância', () => {
    assert.deepEqual(closeCash(500_000, [11_400_000], [200_000], 11_700_000, 50_000), { expected: 11_700_000, difference: 0, requiresJustification: false });
    assert.equal(closeCash(500_000, [11_400_000], [200_000], 11_600_000, 50_000).requiresJustification, true);
  });
});

describe('EMS — Despesas e remunerações', () => {
  const base: Expense = { status: 'DRAFT', categoryCode: 'FUEL', costCenterId: 1, vesselId: 1, quantity: 2000, uom: 'LTR', gross: 57_000_000, currency: 'AOA', exchangeRate: 1, receiptAttached: true, paid: 0 };
  const rules = { requiresVessel: true, requiresFishing: false, requiresReceipt: true };
  it('EMSR-001/006: validação na submissão', () => {
    assert.deepEqual(submitViolations(base, rules), []);
    assert.deepEqual(ids(submitViolations({ ...base, receiptAttached: false, uom: undefined }, rules)), ['EMSR-001', 'EMSR-006']);
  });
  it('EMSR-002: segregação de funções', () => {
    const s = move(base, 'SUBMITTED', 'u1');
    assert.throws(() => move(s, 'APPROVED', 'u1'), (e: unknown) => e instanceof DomainError && e.violations[0].ruleId === 'EMSR-002');
    assert.equal(move(s, 'APPROVED', 'u2').status, 'APPROVED');
    assert.throws(() => move(s, 'REJECTED', 'u2'), /motivo/);
  });
  it('EMSR-003: aprovadores por limite de valor', () => {
    const r = [{ minAoa: 0, maxAoa: 50_000_000, role: 'FINANCE', level: 1 }, { minAoa: 50_000_001, role: 'FINANCE', level: 1 }, { minAoa: 50_000_001, role: 'MANAGEMENT', level: 2 }];
    assert.deepEqual(requiredApprovers(10_000_000, 'FUEL', r), ['FINANCE']);
    assert.deepEqual(requiredApprovers(57_000_000, 'FUEL', r), ['FINANCE', 'MANAGEMENT']);
  });
  it('EMSR-004: pagamentos parciais e totais', () => {
    const a = move(move(base, 'SUBMITTED', 'u1'), 'APPROVED', 'u2');
    assert.throws(() => pay(base, 1), /aprovadas/);
    const p1 = pay(a, 20_000_000);
    assert.equal(p1.status, 'APPROVED');
    assert.equal(pay(p1, 37_000_000).status, 'PAID');
    assert.throws(() => pay(p1, 37_000_001), /excede/);
  });
  it('EMSR-005: conversão para AOA', () => {
    assert.equal(toAoa(10_000, 1050.5), 10_505_000);
  });
  it('quinhões por pontos somam o total', () => {
    const r = splitByPoints(9_200_000, [{ employeeId: 1, points: 3 }, { employeeId: 2, points: 2 }, { employeeId: 3, points: 1 }, { employeeId: 4, points: 1 }]);
    assert.equal(r.reduce((a, x) => a + x.amount, 0), 9_200_000);
    assert.ok(r[0].amount > r[1].amount && r[1].amount > r[2].amount);
  });
  it('INSS 3% / 8% e líquido', () => {
    assert.deepEqual(inss(10_000_000, 3, 8), { employee: 300_000, employer: 800_000 });
    assert.equal(netPay(10_000_000, 500_000, 1_000_000, 3), 8_200_000);
  });
  it('tabela do IRT vem da configuração (ems.IRT_BRACKET): escolhe a versão em vigor na data', () => {
    const rows = [
      { validFrom: '2025-01-01', lowerAoa: 0, upperAoa: null, fixedAoa: 0, ratePct: 10, excessOverAoa: 0 },
      { validFrom: '2026-01-01', lowerAoa: 150000, upperAoa: null, fixedAoa: 12500, ratePct: 16, excessOverAoa: 150000 },
      { validFrom: '2026-01-01', lowerAoa: 0, upperAoa: 150000, fixedAoa: 0, ratePct: 0, excessOverAoa: 0 },
    ];
    assert.deepEqual(irtTable(rows, '2025-06-30'), [{ lower: 0, upper: null, fixed: 0, rateBp: 1000, excess: 0 }]);
    assert.deepEqual(irtTable(rows, '2026-03-31').map((b) => b.lower), [0, 15_000_000]);
    assert.deepEqual(irtTable(rows, '2024-12-31'), []);
  });
});

describe('EMD — Indicadores', () => {
  it('CPUE, margem, custo/kg, combustível/t', () => {
    assert.equal(cpue(24000, 14 / 24), 24000 / (14 / 24));
    assert.equal(cpue(100, 0), null);
    assert.deepEqual(margin(80_000_000, 57_000_000), { margin: 23_000_000, marginPct: 0.2875 });
    assert.equal(costPerKg(57_000_000, 24000), 2375);
    assert.equal(fuelPerTonne(2000, 24000), 2000 / 24);
  });
  it('DSO e estado das metas', () => {
    assert.equal(dso(1_000_000, 3_000_000, 30), 10);
    assert.equal(kpiState(0.10, 'UP', 0.20, 0.15), 'CRITICAL');
    assert.equal(kpiState(0.18, 'UP', 0.20, 0.15), 'WARNING');
    assert.equal(kpiState(25, 'DOWN', 20, 30), 'WARNING');
    assert.equal(kpiState(10, 'DOWN', 20, 30), 'OK');
  });
});

describe('PLT — Sincronização offline (PLTR-005)', () => {
  const server = { version: 3, data: { status: 'IN_PROGRESS', remarks: 'a', fuel: 900 }, fieldUpdatedAt: { status: '2026-10-19T08:00:00Z', remarks: '2026-10-19T07:00:00Z' } };
  it('sem conflito quando a versão base coincide', () => {
    const r = merge(server, { mutationUid: 'm1', table: 'FISHING', key: 'f1', baseVersion: 3, changed: { remarks: 'b' }, clientAt: '2026-10-19T09:00:00Z' });
    assert.equal(r.status, 'APPLIED');
    assert.equal(r.data.remarks, 'b');
  });
  it('LWW por campo: servidor mais recente ganha e o conflito é registado', () => {
    const r = merge(server, { mutationUid: 'm2', table: 'FISHING', key: 'f1', baseVersion: 2, changed: { status: 'COMPLETED', remarks: 'c' }, clientAt: '2026-10-19T07:30:00Z' });
    assert.equal(r.status, 'CONFLICT');
    assert.equal(r.data.status, 'IN_PROGRESS');
    assert.equal(r.data.remarks, 'c');
    assert.deepEqual(r.conflicts, ['status']);
  });
  it('dados fiscais: servidor autoritativo', () => {
    const r = merge(server, { mutationUid: 'm3', table: 'SALES_DOCUMENT', key: 'd1', baseVersion: 1, changed: { grossTotal: 1 }, clientAt: '2026-10-19T09:00:00Z' });
    assert.equal(r.status, 'REJECTED');
  });
  it('fila local é idempotente e preserva a ordem', () => {
    const q = new OutboxQueue();
    const m = (u: string) => ({ mutationUid: u, table: 'T', key: 'k', baseVersion: null, changed: {}, clientAt: '' });
    q.enqueue(m('1')); q.enqueue(m('2')); q.enqueue(m('1'));
    assert.equal(q.size, 2);
    assert.deepEqual(q.nextBatch(1).map((x) => x.mutationUid), ['1']);
    q.acknowledge(['1']);
    assert.deepEqual(q.nextBatch().map((x) => x.mutationUid), ['2']);
  });
});

describe('arredondamento de valores grandes (venda POS recusada)', () => {
  it('150 cx × 35 000 Kz e 200 cx × 50 000 Kz dão totais exatos, como no servidor', () => {
    assert.equal(roundHalfUp(150 * 3500000), 525000000);
    assert.equal(roundHalfUp(1.005 * 100), 101);
    assert.equal(roundHalfUp(-2.5), -3);
    const a = computeLine({ quantity: 150, unitPriceBase: 3500000, discount: 0, taxPercent: 14, taxCode: 'NOR' });
    const b = computeLine({ quantity: 200, unitPriceBase: 5000000, discount: 0, taxPercent: 14, taxCode: 'NOR' });
    assert.deepEqual(documentTotals([a, b]), { netTotal: 1525000000, taxPayable: 213500000, grossTotal: 1738500000 });
  });
});
