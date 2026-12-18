/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
/** Sócios e quotas da embarcação (FPL-008, FPL-009) e distribuição de resultados (EMSR-008). */
import { apportion, type Cents, DomainError, roundHalfUp, type RuleViolation } from '../shared/common.ts';

export interface Share {
  partnerId: number;
  percent: number; // 0 < x ≤ 100, até 4 casas decimais
  active: boolean;
}

/** FPL-008: um sócio uma só quota ativa; FPL-009: quotas entre 0 e 100 e soma de 100 % (igual a FishingRules.ShareholdingViolations, C#). */
export function validateShares(shares: Share[]): RuleViolation[] {
  const active = shares.filter((s) => s.active);
  const v: RuleViolation[] = [];
  const count = new Map<number, number>();
  for (const s of active) count.set(s.partnerId, (count.get(s.partnerId) ?? 0) + 1);
  for (const [p, n] of count) if (n > 1) v.push({ ruleId: 'FPL-008', message: `O sócio ${p} tem mais do que uma quota ativa.` });
  for (const s of active) if (s.percent <= 0 || s.percent > 100) v.push({ ruleId: 'FPL-009', message: `Quota inválida (${s.percent}%).` });
  const total = roundHalfUp(active.reduce((a, s) => a + s.percent, 0), 4);
  if (active.length > 0 && total !== 100) v.push({ ruleId: 'FPL-009', message: `A soma das quotas ativas é ${total}% (deve ser 100%).` });
  return v;
}

/** EMSR-008: repartição pelas quotas (4 casas decimais) pelo maior resto — a soma é exatamente o montante. */
export function profitSplit(amount: Cents, shares: number[]): Cents[] {
  if (shares.length === 0) throw new DomainError([{ ruleId: 'EMSR-008', message: 'A embarcação não tem sócios com quota em vigor no fim do período.' }]);
  const w = shares.map((s) => roundHalfUp(s * 10000));
  const sum = w.reduce((a, b) => a + b, 0);
  if (sum !== 1_000_000) throw new DomainError([{ ruleId: 'FPL-009', message: `As quotas somam ${sum / 10000}% (devem somar 100%).` }]);
  return amount === 0 ? shares.map(() => 0) : apportion(amount, w);
}

export interface DistributionLine {
  partnerId: number;
  percent: number;
  amount: Cents;
}

/**
 * Reparte o montante distribuível pelos sócios segundo as quotas em vigor no fim do período.
 * A soma das parcelas é sempre igual ao montante (método do maior resto ao cêntimo).
 */
export function distributeProfit(distributable: Cents, shares: Share[]): DistributionLine[] {
  const active = shares.filter((s) => s.active);
  const errors = validateShares(active);
  if (errors.length) throw new Error(errors.map((e) => e.message).join(' '));
  const amounts = profitSplit(distributable, active.map((s) => s.percent));
  return active.map((s, i) => ({ partnerId: s.partnerId, percent: s.percent, amount: amounts[i] }));
}

/** EMSR-008: distribuível = resultado − retenção (nunca negativo), ou o montante pedido se não o exceder. */
export function distributableAmount(revenue: Cents, expenses: Cents, retained: Cents, requested?: Cents): Cents {
  const max = Math.max(revenue - expenses - retained, 0);
  if (requested === undefined || requested === null) return max;
  if (requested < 0 || requested > max)
    throw new DomainError([{ ruleId: 'EMSR-008', message: 'O montante a distribuir não pode exceder o resultado menos as retenções.' }]);
  return requested;
}
