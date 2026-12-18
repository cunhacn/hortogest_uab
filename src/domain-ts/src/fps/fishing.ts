/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
/** Planeamento e execução de pescas — máquina de estados (Figura de estados da pesca) e regras FPL-002/005/006/007/010/013/014/015. */
import { addDays, dayNumber, DomainError, HOUR_MS, type RuleViolation } from '../shared/common.ts';

export type FishingStatus = 'PLANNED' | 'PENDING' | 'IN_PROGRESS' | 'COMPLETED' | 'CANCELLED';

const TRANSITIONS: Record<FishingStatus, FishingStatus[]> = {
  PLANNED: ['IN_PROGRESS', 'PENDING', 'CANCELLED'],
  PENDING: ['PLANNED', 'CANCELLED'],
  IN_PROGRESS: ['COMPLETED'],
  COMPLETED: [],
  CANCELLED: [],
};

/** Máquina de estados da pesca (FPS-STATE), igual a FishingRules.TransitionAllowed (C#). */
export function canTransition(from: FishingStatus, to: FishingStatus): boolean {
  return TRANSITIONS[from]?.includes(to) ?? false;
}

export interface Certificate {
  typeCode: string;
  requiredForFishing: boolean;
  validFrom: Date;
  validTo: Date;
  active: boolean;
}

export interface VesselContext {
  vesselId: number;
  statusAllowsFishing: boolean;
  certificates: Certificate[];
  requiredCertificateTypes: string[];
  lastPreventiveMaintenanceEnd?: Date;
}

export interface FishingParams {
  licenseExpiryBlockDays: number; // FPL-007
  preventiveMaintMaxMonths: number; // FPL-010
}

export const DEFAULT_PARAMS: FishingParams = { licenseExpiryBlockDays: 7, preventiveMaintMaxMonths: 12 };

function covers(c: Certificate, d: Date): boolean {
  return c.active && dayNumber(c.validFrom) <= dayNumber(d) && dayNumber(d) <= dayNumber(c.validTo);
}

function minusMonths(d: Date, months: number): Date {
  const r = new Date(d.getTime());
  r.setUTCMonth(r.getUTCMonth() - months);
  return r;
}

/** Regras de elegibilidade de uma pesca para uma embarcação e data de partida (espelha fps.fn_fishing_rule_violations). */
export function eligibilityViolations(v: VesselContext, departure: Date, p: FishingParams = DEFAULT_PARAMS): RuleViolation[] {
  const out: RuleViolation[] = [];
  if (!v.statusAllowsFishing) out.push({ ruleId: 'FPL-002', message: 'A embarcação não está num estado que permita pescas.' });
  for (const type of v.requiredCertificateTypes) {
    if (!v.certificates.some((c) => c.typeCode === type && covers(c, departure))) {
      out.push({ ruleId: 'FPL-006', message: `Documento obrigatório inválido ou em falta: ${type}.` });
    }
  }
  const licenses = v.certificates.filter((c) => c.typeCode === 'FISHING_LICENSE' && covers(c, departure));
  if (licenses.length > 0 && !licenses.some((c) => dayNumber(c.validTo) >= dayNumber(addDays(departure, p.licenseExpiryBlockDays)))) {
    out.push({ ruleId: 'FPL-007', message: `A licença de pesca expira a menos de ${p.licenseExpiryBlockDays} dia(s) da partida.` });
  }
  const limit = minusMonths(departure, p.preventiveMaintMaxMonths);
  if (!v.lastPreventiveMaintenanceEnd || v.lastPreventiveMaintenanceEnd < limit) {
    out.push({ ruleId: 'FPL-010', message: `Sem manutenção preventiva concluída nos últimos ${p.preventiveMaintMaxMonths} meses.` });
  }
  return out;
}

export interface Fishing {
  uid: string;
  vesselId: number;
  status: FishingStatus;
  plannedDeparture: Date;
  plannedReturn: Date;
  actualDeparture?: Date;
  actualReturn?: Date;
  cancelReason?: string;
  pendingReason?: string;
}

export function transition(f: Fishing, to: FishingStatus, extra: Partial<Fishing> = {}): Fishing {
  if (!canTransition(f.status, to)) {
    throw new DomainError([{ ruleId: 'FPS-STATE', message: `Transição de estado da pesca inválida: ${f.status} → ${to}.` }]);
  }
  const next: Fishing = { ...f, ...extra, status: to };
  if (to === 'CANCELLED' && !next.cancelReason) {
    throw new DomainError([{ ruleId: 'FPS-STATE', message: 'O cancelamento exige um motivo.' }]);
  }
  return next;
}

/** FPL-005: reação à mudança de estado da embarcação. */
export function onVesselStatusChanged(
  fishings: Fishing[],
  allowsFishing: boolean,
  now: Date,
  eligibleAt: (departure: Date) => boolean = () => true,
): Fishing[] {
  return fishings.map((f) => {
    if (!allowsFishing && f.status === 'PLANNED') return { ...f, status: 'PENDING', pendingReason: 'Embarcação indisponível (FPL-005).' };
    if (allowsFishing && f.status === 'PENDING' && f.plannedDeparture > now && eligibleAt(f.plannedDeparture)) {
      return { ...f, status: 'PLANNED', pendingReason: undefined };
    }
    return f;
  });
}

/** FPL-005: pescas pendentes no dia previsto são canceladas automaticamente. */
export function cancelOverduePending(fishings: Fishing[], now: Date): Fishing[] {
  return fishings.map((f) =>
    f.status === 'PENDING' && dayNumber(f.plannedDeparture) <= dayNumber(now)
      ? { ...f, status: 'CANCELLED', cancelReason: 'VESSEL_UNAVAILABLE' }
      : f,
  );
}

export interface CrewPresence {
  employeeId: number;
  canBeMaster: boolean;
  present: boolean | null;
}

/** FPL-013: só se inicia a pesca com mestre presente, tripulação mínima e presenças confirmadas; FPL-011: lotação. */
export function startViolations(crew: CrewPresence[], visitors: number, capacity: number | null, minCrew: number): RuleViolation[] {
  const present = crew.filter((c) => c.present === true);
  const v: RuleViolation[] = [];
  if (!present.some((c) => c.canBeMaster)) v.push({ ruleId: 'FPL-013', message: 'Não há mestre presente a bordo.' });
  if (present.length < minCrew) v.push({ ruleId: 'FPL-013', message: `Tripulação presente (${present.length}) abaixo do mínimo (${minCrew}).` });
  if (crew.some((c) => c.present === null)) v.push({ ruleId: 'FPL-013', message: 'Existem presenças por confirmar.' });
  if (capacity !== null && present.length + visitors > capacity) v.push({ ruleId: 'FPL-011', message: `Lotação excedida (${present.length + visitors} > ${capacity}).` });
  return v;
}

export interface CompletionData {
  finalFuelLitres?: number;
  estimatedCatchKg?: number;
  actualReturn?: Date;
  actualDeparture?: Date;
}

/** FPL-014: leitura final de combustível, produção registada (pode ser 0) e regresso depois da partida. */
export function completionViolations(d: CompletionData): RuleViolation[] {
  const v: RuleViolation[] = [];
  if (d.finalFuelLitres === undefined || d.finalFuelLitres === null || d.finalFuelLitres < 0) v.push({ ruleId: 'FPL-014', message: 'Falta a leitura final de combustível.' });
  if (!(d.estimatedCatchKg !== undefined && d.estimatedCatchKg >= 0)) v.push({ ruleId: 'FPL-014', message: 'Falta o registo da produção estimada (pode ser 0).' });
  if (!d.actualDeparture || !d.actualReturn || d.actualReturn <= d.actualDeparture) v.push({ ruleId: 'FPL-014', message: 'A hora de regresso tem de ser posterior à partida.' });
  return v;
}

export function durationHours(f: Fishing): number {
  const dep = f.actualDeparture ?? f.plannedDeparture;
  const ret = f.actualReturn ?? f.plannedReturn;
  return (ret.getTime() - dep.getTime()) / HOUR_MS;
}
