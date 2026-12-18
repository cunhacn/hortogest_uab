/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { describe, it } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { isValidIban, isValidImo } from '../src/shared/identifiers.ts';
import { taxCeil, formatDocumentNo, parseDocumentNo, type DocType } from '../src/fss/invoicing.ts';
import { apportion } from '../src/shared/common.ts';
import { beaufortFromKnots } from '../src/fps/environment.ts';
import { crewSharePool, irt, payslip, type IrtBracket } from '../src/ems/remuneration.ts';
import { distributeProfit } from '../src/fps/partners.ts';

const V = JSON.parse(readFileSync(new URL('../../../tests/vectors/domain-vectors.json', import.meta.url), 'utf8'));

describe('Vetores partilhados TS/.NET', () => {
  it('IMO válidos e inválidos (IMO A.1117(30))', () => {
    for (const s of V.imo.valid) assert.equal(isValidImo(s), true, s);
    for (const s of V.imo.invalid) assert.equal(isValidImo(s), false, s);
  });
  it('IBAN válidos e inválidos (ISO 13616)', () => {
    for (const s of V.iban.valid) assert.equal(isValidIban(s), true, s);
    for (const s of V.iban.invalid) assert.equal(isValidIban(s), false, s);
  });
  it('Imposto arredondado ao cêntimo superior (AGT)', () => {
    for (const c of V.taxCeil) assert.equal(taxCeil(c.net, c.percent), c.tax, JSON.stringify(c));
  });
  it('Repartição pelo maior resto preserva o total', () => {
    for (const c of V.apportion) {
      const r = apportion(c.total, c.weights);
      assert.deepEqual(r, c.result);
      assert.equal(r.reduce((a: number, b: number) => a + b, 0), c.total);
    }
  });
  it('Escala de Beaufort (WMO)', () => {
    for (const c of V.beaufort) assert.equal(beaufortFromKnots(c.kn), c.force, `${c.kn} kn`);
  });
  it('Quinhão da tripulação (EMSR-007)', () => {
    for (const c of V.crewSharePool) assert.equal(crewSharePool(c), c.pool);
  });
  it('Formato do documentNo (SAF-T/AGT) é reversível', () => {
    for (const c of V.documentNo) {
      assert.equal(formatDocumentNo(c.type as DocType, c.series, c.number), c.documentNo);
      assert.deepEqual(parseDocumentNo(c.documentNo), { type: c.type, series: c.series, number: c.number });
    }
  });
  it('IRT 2026, recibo de vencimento e repartição pelos sócios (EMSR-007/008)', () => {
    // a tabela vem dos vetores partilhados (a mesma que o .NET usa), não do código de produção
    const table: IrtBracket[] = V.irtTable2026.map((b: { lower: number; upper: number | null; fixed: number; rate_bp: number; excess: number }) =>
      ({ lower: b.lower, upper: b.upper, fixed: b.fixed, rateBp: b.rate_bp, excess: b.excess }));
    for (const c of V.irt2026) assert.equal(irt(c.taxable, table), c.irt);
    for (const c of V.payslip2026) {
      const { openAdvances, ...expected } = c;
      assert.deepEqual(payslip(c.gross, openAdvances, table, 3, 8), expected);   // INSS 3 % / 8 % (parâmetros de referência)
    }
    for (const c of V.profitSplit)
      assert.deepEqual(distributeProfit(c.distributable, c.shares.map((p: number, i: number) => ({ partnerId: i, percent: p, active: true }))).map((x) => x.amount), c.amounts);
  });
});
