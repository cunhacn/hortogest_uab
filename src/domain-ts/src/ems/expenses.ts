/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
/** Despesas — fluxo de aprovação e regras EMSR-001..006. */
import { type Cents, DomainError, roundHalfUp, type RuleViolation } from '../shared/common.ts';

export type ExpenseStatus = 'DRAFT' | 'SUBMITTED' | 'APPROVED' | 'REJECTED' | 'PAID' | 'CANCELLED';

const FLOW: Record<ExpenseStatus, ExpenseStatus[]> = {
  DRAFT: ['SUBMITTED', 'CANCELLED'],
  SUBMITTED: ['APPROVED', 'REJECTED', 'DRAFT'],
  APPROVED: ['PAID', 'CANCELLED'],
  REJECTED: ['DRAFT', 'CANCELLED'],
  PAID: [],
  CANCELLED: [],
};

export interface Expense {
  status: ExpenseStatus;
  categoryCode: string;
  costCenterId?: number;
  vesselId?: number;
  fishingUid?: string;
  quantity?: number;
  uom?: string;
  gross: Cents;
  currency: string;
  exchangeRate: number; // AOA por unidade da moeda
  receiptAttached: boolean;
  submittedBy?: string;
  approvedBy?: string;
  rejectionReason?: string;
  paid: Cents;
}

export interface CategoryRules {
  requiresVessel: boolean;
  requiresFishing: boolean;
  requiresReceipt: boolean;
}

export function submitViolations(e: Expense, rules: CategoryRules): RuleViolation[] {
  const v: RuleViolation[] = [];
  if (!e.costCenterId) v.push({ ruleId: 'EMSR-001', message: 'Centro de custo em falta.' });
  if (rules.requiresReceipt && !e.receiptAttached) v.push({ ruleId: 'EMSR-001', message: 'Comprovativo em falta.' });
  if (rules.requiresVessel && !e.vesselId) v.push({ ruleId: 'EMSR-001', message: 'A categoria exige embarcação.' });
  if (rules.requiresFishing && !e.fishingUid) v.push({ ruleId: 'EMSR-001', message: 'A categoria exige pesca.' });
  if (e.categoryCode === 'FUEL' && (!e.quantity || e.uom !== 'LTR')) v.push({ ruleId: 'EMSR-006', message: 'Combustível exige quantidade em litros.' });
  if (e.gross <= 0) v.push({ ruleId: 'EMSR-001', message: 'Valor tem de ser positivo.' });
  return v;
}

export function move(e: Expense, to: ExpenseStatus, actor: string, reason?: string): Expense {
  if (!FLOW[e.status].includes(to)) throw new DomainError([{ ruleId: 'EMS-STATE', message: `Transição inválida ${e.status} → ${to}.` }]);
  if (to === 'SUBMITTED') return { ...e, status: to, submittedBy: actor };
  if (to === 'APPROVED' || to === 'REJECTED') {
    if (e.submittedBy === actor) throw new DomainError([{ ruleId: 'EMSR-002', message: 'Quem submete não pode aprovar/rejeitar a própria despesa.' }]);
    if (to === 'REJECTED' && !reason) throw new DomainError([{ ruleId: 'EMSR-002', message: 'A rejeição exige motivo.' }]);
    return { ...e, status: to, approvedBy: actor, rejectionReason: reason };
  }
  return { ...e, status: to };
}

export interface ApprovalRule {
  categoryCode?: string;
  minAoa: Cents;
  maxAoa?: Cents;
  role: string;
  level: number;
}

/**
 * EMSR-003: papéis (ordenados por nível) que têm de aprovar uma despesa deste valor e categoria — em cada nível a regra da
 * categoria prevalece sobre a geral (igual a EmsRules.ApprovalLevels, C#).
 */
export function requiredApprovers(amountAoa: Cents, categoryCode: string, rules: ApprovalRule[]): string[] {
  const matching = rules
    .map((r, i) => ({ r, i }))
    .filter(({ r }) => (r.categoryCode === undefined || r.categoryCode === categoryCode) && amountAoa >= r.minAoa && (r.maxAoa === undefined || amountAoa <= r.maxAoa))
    .sort((a, b) => a.r.level - b.r.level || (a.r.categoryCode === undefined ? 1 : 0) - (b.r.categoryCode === undefined ? 1 : 0) || a.i - b.i);
  const seen = new Set<number>();
  const out: string[] = [];
  for (const { r } of matching) if (!seen.has(r.level)) { seen.add(r.level); out.push(r.role); }
  return out;
}

/** EMSR-004: pagamentos só de despesas aprovadas e até ao valor total. */
export function pay(e: Expense, amount: Cents): Expense {
  if (e.status !== 'APPROVED') throw new DomainError([{ ruleId: 'EMSR-004', message: 'Só despesas aprovadas podem ser pagas.' }]);
  if (amount <= 0 || e.paid + amount > e.gross) throw new DomainError([{ ruleId: 'EMSR-004', message: 'Pagamento excede o valor em dívida.' }]);
  const paid = e.paid + amount;
  return { ...e, paid, status: paid === e.gross ? 'PAID' : 'APPROVED' };
}

/** EMSR-005: conversão para AOA à taxa BNA do dia da despesa, ao cêntimo. */
export function toAoa(amount: Cents, rate: number): Cents {
  if (!(rate > 0)) throw new DomainError([{ ruleId: 'EMSR-005', message: 'Taxa de câmbio inválida.' }]);
  return roundHalfUp(amount * rate);
}
