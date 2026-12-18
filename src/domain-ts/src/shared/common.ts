/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
/**
 * Tipos e utilitários comuns do domínio HortoGest (partilhados pela app web e pela app móvel).
 * Valores monetários são sempre inteiros em cêntimos (1 Kz = 100) para evitar erros de vírgula flutuante.
 */
export type Cents = number;

export interface RuleViolation {
  ruleId: string;
  message: string;
}

export class DomainError extends Error {
  constructor(public readonly violations: RuleViolation[]) {
    super(violations.map((v) => `${v.ruleId}: ${v.message}`).join(" "));
    this.name = "DomainError";
  }
}

export function ensure(violations: RuleViolation[]): void {
  if (violations.length > 0) throw new DomainError(violations);
}

export const HOUR_MS = 3_600_000;
export const DAY_MS = 86_400_000;

export function addDays(d: Date, days: number): Date {
  return new Date(d.getTime() + days * DAY_MS);
}

/** Data (sem hora) em UTC, como inteiro de dias desde a época — usado para comparar datas de validade. */
export function dayNumber(d: Date): number {
  return Math.floor(
    Date.UTC(d.getUTCFullYear(), d.getUTCMonth(), d.getUTCDate()) / DAY_MS
  );
}

export function overlaps(
  aStart: Date,
  aEnd: Date,
  bStart: Date,
  bEnd: Date
): boolean {
  return aStart.getTime() < bEnd.getTime() && bStart.getTime() < aEnd.getTime();
}

/**
 * Reparte um montante inteiro (cêntimos) por pesos, pelo método do maior resto (Hamilton),
 * garantindo que a soma das parcelas é exatamente igual ao total (EMSR-007, EMSR-008).
 * Em empate de restos, ganha o maior peso e depois a ordem original.
 */
export function apportion(total: Cents, weights: number[]): Cents[] {
  if (!Number.isInteger(total) || total < 0)
    throw new RangeError("total deve ser um inteiro ≥ 0");
  const sum = weights.reduce((a, b) => a + b, 0);
  if (weights.length === 0 || sum <= 0) throw new RangeError("pesos inválidos");
  const raw = weights.map((w) => (total * w) / sum);
  const base = raw.map(Math.floor);
  let remainder = total - base.reduce((a, b) => a + b, 0);
  const order = raw
    .map((r, i) => ({ i, frac: r - Math.floor(r), w: weights[i] }))
    .sort((a, b) => b.frac - a.frac || b.w - a.w || a.i - b.i);
  for (let k = 0; remainder > 0; k = (k + 1) % order.length, remainder--)
    base[order[k].i] += 1;
  return base;
}

/** Arredondamento «meio para longe do zero» com correção do erro binário (igual ao MidpointRounding.AwayFromZero do servidor). */
export function roundHalfUp(x: number, digits = 0): number {
  const f = 10 ** digits;
  // 15 algarismos significativos corrigem o erro binário (1.005 × 100 = 100.4999…) sem acrescentar nada a valores exatos;
  // a antiga folga relativa (1e-9 × v) somava 1 cêntimo a partir de 5 000 000 Kz (ex.: 150 × 35 000 Kz).
  const v = Number((Math.abs(x) * f).toPrecision(15));
  const r = Math.floor(v + 0.5);
  return ((x < 0 ? -1 : 1) * r) / f;
}

/** Arredondamento bancário (meio para o par), igual ao MidpointRounding.ToEven do servidor. */
export function roundHalfEven(x: number, digits = 0): number {
  const f = 10 ** digits;
  const v = x * f;
  const fl = Math.floor(v);
  const diff = v - fl;
  const eps = 1e-9 * Math.max(1, Math.abs(v));
  let r: number;
  if (Math.abs(diff - 0.5) <= eps) r = fl % 2 === 0 ? fl : fl + 1;
  else r = Math.round(v);
  return r / f;
}
