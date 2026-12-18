/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { describe, it } from 'node:test';
import assert from 'node:assert/strict';
import { addDays, DomainError, HOUR_MS } from '../src/shared/common.ts';
import { validateShares, distributeProfit, distributableAmount } from '../src/fps/partners.ts';
import {
  canTransition, eligibilityViolations, transition, onVesselStatusChanged, cancelOverduePending,
  startViolations, completionViolations, type Fishing, type VesselContext,
} from '../src/fps/fishing.ts';
import { assignmentViolations, type Employee, type Trip } from '../src/fps/crew.ts';
import { tripRisk, shouldAlert } from '../src/fps/environment.ts';
import { estimateTank, volumeViolations } from '../src/fps/production.ts';
import { isValidShipMmsi, toAngolaE164, isE164 } from '../src/shared/identifiers.ts';

const NOW = new Date('2026-10-19T06:00:00Z');
const ids = (v: { ruleId: string }[]) => v.map((x) => x.ruleId);

function vessel(over: Partial<VesselContext> = {}): VesselContext {
  return {
    vesselId: 1,
    statusAllowsFishing: true,
    requiredCertificateTypes: ['FISHING_LICENSE', 'SEAWORTHINESS'],
    certificates: [
      { typeCode: 'FISHING_LICENSE', requiredForFishing: true, validFrom: addDays(NOW, -30), validTo: addDays(NOW, 200), active: true },
      { typeCode: 'SEAWORTHINESS', requiredForFishing: true, validFrom: addDays(NOW, -30), validTo: addDays(NOW, 300), active: true },
    ],
    lastPreventiveMaintenanceEnd: addDays(NOW, -60),
    ...over,
  };
}

describe('FPS — Sócios (FPL-008/009) e distribuição (EMSR-008)', () => {
  it('aceita quotas que somam 100%', () => {
    assert.deepEqual(validateShares([{ partnerId: 1, percent: 60, active: true }, { partnerId: 2, percent: 40, active: true }]), []);
  });
  it('aceita quotas com casas decimais que somam 100%', () => {
    assert.deepEqual(validateShares([1, 2, 3].map((p) => ({ partnerId: p, percent: 33.3333, active: true })).concat([{ partnerId: 4, percent: 0.0001, active: true }])), []);
  });
  it('rejeita soma diferente de 100% (FPL-009)', () => {
    assert.deepEqual(ids(validateShares([{ partnerId: 1, percent: 60, active: true }, { partnerId: 2, percent: 30, active: true }])), ['FPL-009']);
  });
  it('ignora quotas inativas na soma', () => {
    assert.deepEqual(validateShares([{ partnerId: 1, percent: 100, active: true }, { partnerId: 2, percent: 50, active: false }]), []);
  });
  it('rejeita sócio duplicado (FPL-008)', () => {
    assert.ok(ids(validateShares([{ partnerId: 1, percent: 50, active: true }, { partnerId: 1, percent: 50, active: true }])).includes('FPL-008'));
  });
  it('distribui resultados sem perder cêntimos', () => {
    const r = distributeProfit(100_000_01, [{ partnerId: 1, percent: 33.3333, active: true }, { partnerId: 2, percent: 33.3333, active: true }, { partnerId: 3, percent: 33.3334, active: true }]);
    assert.equal(r.reduce((a, x) => a + x.amount, 0), 100_000_01);
  });
  it('montante distribuível nunca negativo', () => {
    assert.equal(distributableAmount(100, 200, 0), 0);
    assert.equal(distributableAmount(1000, 200, 300), 500);
  });
});

describe('FPS — Elegibilidade da pesca (FPL-002/006/007/010)', () => {
  it('embarcação elegível não tem violações', () => {
    assert.deepEqual(eligibilityViolations(vessel(), addDays(NOW, 1)), []);
  });
  it('FPL-002: estado não operacional', () => {
    assert.deepEqual(ids(eligibilityViolations(vessel({ statusAllowsFishing: false }), addDays(NOW, 1))), ['FPL-002']);
  });
  it('FPL-006: certificado obrigatório em falta', () => {
    const v = vessel();
    v.certificates = v.certificates.filter((c) => c.typeCode !== 'SEAWORTHINESS');
    assert.deepEqual(ids(eligibilityViolations(v, addDays(NOW, 1))), ['FPL-006']);
  });
  it('FPL-006: licença caducada na data da partida', () => {
    assert.ok(ids(eligibilityViolations(vessel(), addDays(NOW, 201))).includes('FPL-006'));
  });
  it('FPL-007: licença expira a menos de 7 dias da partida', () => {
    assert.deepEqual(ids(eligibilityViolations(vessel(), addDays(NOW, 196))), ['FPL-007']);
  });
  it('FPL-007: exatamente 7 dias de margem é aceite', () => {
    assert.deepEqual(eligibilityViolations(vessel(), addDays(NOW, 193)), []);
  });
  it('FPL-010: sem manutenção preventiva nos últimos 12 meses', () => {
    assert.deepEqual(ids(eligibilityViolations(vessel({ lastPreventiveMaintenanceEnd: addDays(NOW, -400) }), addDays(NOW, 1))), ['FPL-010']);
    assert.deepEqual(ids(eligibilityViolations(vessel({ lastPreventiveMaintenanceEnd: undefined }), addDays(NOW, 1))), ['FPL-010']);
  });
  it('parâmetros configuráveis alteram o resultado', () => {
    assert.deepEqual(eligibilityViolations(vessel(), addDays(NOW, 196), { licenseExpiryBlockDays: 3, preventiveMaintMaxMonths: 12 }), []);
  });
});

describe('FPS — Máquina de estados e FPL-005', () => {
  const f: Fishing = { uid: 'f1', vesselId: 1, status: 'PLANNED', plannedDeparture: addDays(NOW, 1), plannedReturn: new Date(addDays(NOW, 1).getTime() + 12 * HOUR_MS) };
  it('transições válidas e inválidas', () => {
    assert.equal(canTransition('PLANNED', 'IN_PROGRESS'), true);
    assert.equal(canTransition('PENDING', 'PLANNED'), true);
    assert.equal(canTransition('PLANNED', 'COMPLETED'), false);
    assert.equal(canTransition('COMPLETED', 'CANCELLED'), false);
    assert.equal(canTransition('IN_PROGRESS', 'CANCELLED'), false);
  });
  it('cancelamento exige motivo', () => {
    assert.throws(() => transition(f, 'CANCELLED'), DomainError);
    assert.equal(transition(f, 'CANCELLED', { cancelReason: 'WEATHER' }).status, 'CANCELLED');
  });
  it('transição inválida lança DomainError', () => {
    assert.throws(() => transition(f, 'COMPLETED'), /inválida/);
  });
  it('avaria coloca pescas planeadas em PENDING', () => {
    const [r] = onVesselStatusChanged([f], false, NOW);
    assert.equal(r.status, 'PENDING');
  });
  it('reposição devolve PENDING a PLANNED só se elegível e futura', () => {
    const p: Fishing = { ...f, status: 'PENDING' };
    assert.equal(onVesselStatusChanged([p], true, NOW)[0].status, 'PLANNED');
    assert.equal(onVesselStatusChanged([p], true, NOW, () => false)[0].status, 'PENDING');
    assert.equal(onVesselStatusChanged([p], true, addDays(NOW, 2))[0].status, 'PENDING');
  });
  it('pendentes são canceladas no dia previsto', () => {
    const p: Fishing = { ...f, status: 'PENDING' };
    assert.equal(cancelOverduePending([p], NOW)[0].status, 'PENDING');
    const [c] = cancelOverduePending([p], addDays(NOW, 1));
    assert.equal(c.status, 'CANCELLED');
    assert.equal(c.cancelReason, 'VESSEL_UNAVAILABLE');
  });
});

describe('FPS — Início e fim da pesca (FPL-011/013/014)', () => {
  const crew = [
    { employeeId: 1, canBeMaster: true, present: true },
    ...Array.from({ length: 8 }, (_, i) => ({ employeeId: i + 2, canBeMaster: false, present: true as boolean | null })),
  ];
  it('pode iniciar com mestre e tripulação mínima', () => {
    assert.deepEqual(startViolations(crew, 1, 20, 8), []);
  });
  it('FPL-013: sem mestre presente', () => {
    assert.ok(ids(startViolations(crew.map((c) => ({ ...c, canBeMaster: false })), 0, 20, 8)).includes('FPL-013'));
  });
  it('FPL-013: presenças por confirmar', () => {
    assert.ok(ids(startViolations([...crew, { employeeId: 99, canBeMaster: false, present: null }], 0, 20, 8)).includes('FPL-013'));
  });
  it('FPL-011: lotação excedida', () => {
    assert.deepEqual(ids(startViolations(crew, 12, 20, 8)), ['FPL-011']);
  });
  it('FPL-014: dados de fecho obrigatórios', () => {
    assert.equal(completionViolations({ finalFuelLitres: 100, estimatedCatchKg: 0, actualDeparture: NOW, actualReturn: addDays(NOW, 1) }).length, 0);
    assert.equal(completionViolations({ actualDeparture: NOW, actualReturn: NOW }).length, 3);
  });
});

describe('FPS — Tripulação (FPL-003/004/012/021)', () => {
  const emp: Employee = { id: 7, status: 'ACTIVE', isCrewCategory: true, seafarerBookExpiry: addDays(NOW, 100) };
  const trip: Trip = { uid: 't2', departure: addDays(NOW, 3), return: new Date(addDays(NOW, 3).getTime() + 12 * HOUR_MS), status: 'PLANNED' };
  it('escala válida', () => {
    assert.deepEqual(assignmentViolations(emp, trip, [], []), []);
  });
  it('FPL-003: repouso inferior a 12 h', () => {
    const other: Trip = { uid: 't3', departure: new Date(trip.return.getTime() + 8 * HOUR_MS), return: new Date(trip.return.getTime() + 20 * HOUR_MS), status: 'PLANNED' };
    assert.deepEqual(ids(assignmentViolations(emp, trip, [other], [])), ['FPL-003']);
  });
  it('FPL-003: 12 h de repouso exatas são aceites', () => {
    const other: Trip = { uid: 't3', departure: new Date(trip.return.getTime() + 12 * HOUR_MS), return: new Date(trip.return.getTime() + 20 * HOUR_MS), status: 'PLANNED' };
    assert.deepEqual(assignmentViolations(emp, trip, [other], []), []);
  });
  it('pescas canceladas não contam para o repouso', () => {
    const other: Trip = { ...trip, uid: 'x', status: 'CANCELLED' };
    assert.deepEqual(assignmentViolations(emp, trip, [other], []), []);
  });
  it('FPL-004 e FPL-012', () => {
    assert.deepEqual(ids(assignmentViolations({ ...emp, status: 'TERMINATED' }, trip, [], [])), ['FPL-004']);
    assert.deepEqual(ids(assignmentViolations(emp, trip, [], [{ start: addDays(NOW, 2), end: addDays(NOW, 5) }])), ['FPL-012']);
  });
  it('FPL-021: cédula marítima caducada', () => {
    assert.deepEqual(ids(assignmentViolations({ ...emp, seafarerBookExpiry: addDays(NOW, 1) }, trip, [], [])), ['FPL-021']);
  });
});

describe('FPS — Ambiente (FPL-015) e produção (FPL-020)', () => {
  const from = addDays(NOW, 1);
  const to = new Date(from.getTime() + 12 * HOUR_MS);
  const pt = (h: number, windKn: number, waveHeightM: number, gustKn?: number) => ({ validAt: new Date(from.getTime() + h * HOUR_MS), windKn, waveHeightM, gustKn });
  it('verde, amarelo e vermelho', () => {
    assert.equal(tripRisk([pt(1, 8, 0.8), pt(6, 10, 1.0)], from, to), 'GREEN');
    assert.equal(tripRisk([pt(1, 8, 0.8), pt(6, 18, 1.0)], from, to), 'AMBER');
    assert.equal(tripRisk([pt(1, 8, 0.8), pt(6, 10, 2.6)], from, to), 'RED');
    assert.equal(tripRisk([pt(1, 10, 1, 25)], from, to), 'RED');
  });
  it('previsões fora da janela são ignoradas', () => {
    assert.equal(tripRisk([pt(20, 40, 4)], from, to), 'GREEN');
  });
  it('alerta só quando o risco piora ou é vermelho', () => {
    assert.equal(shouldAlert('GREEN', 'AMBER'), true);
    assert.equal(shouldAlert('AMBER', 'AMBER'), false);
    assert.equal(shouldAlert('AMBER', 'GREEN'), false);
    assert.equal(shouldAlert(undefined, 'RED'), true);
  });
  it('estimativa por tanque', () => {
    assert.deepEqual(estimateTank({ tankVolumeM3: 40, fillPercent: 75, kgPerM3: 800, boxNominalKg: 25 }), { volumeM3: 30, weightKg: 24000, boxes: 960 });
    assert.throws(() => estimateTank({ tankVolumeM3: 40, fillPercent: 101, kgPerM3: 800, boxNominalKg: 25 }), /FPL-020/);
    assert.deepEqual(ids(volumeViolations(45, 40)), ['FPL-020']);
  });
  it('identificadores de contacto e rádio', () => {
    assert.equal(isValidShipMmsi('603123456', ['603']), true);
    assert.equal(isValidShipMmsi('224123456', ['603']), false);
    assert.equal(toAngolaE164('923 456 789'), '+244923456789');
    assert.equal(toAngolaE164('12345'), null);
    assert.equal(isE164('+244923456789'), true);
  });
});
