/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
/** Remunerações — quinhão da tripulação (remuneração à parte, EMSR-007), INSS e IRT. Igual a EmsRules (C#). */
import { apportion, type Cents, DomainError, roundHalfUp } from '../shared/common.ts';

export interface CrewShareInput {
  netRevenue: Cents; // receita líquida da pesca
  commonCosts: Cents; // custos comuns da viagem (combustível, gelo, rancho, barcos de apoio)
  crewPercent: number; // percentagem do resultado destinada à tripulação (parâmetro)
}

/** Montante a repartir: (receita − custos comuns) × % tripulação; nunca negativo. */
export function crewSharePool(i: CrewShareInput): Cents {
  const base = i.netRevenue - i.commonCosts;
  return base <= 0 ? 0 : Math.floor((base * roundHalfUp(i.crewPercent * 100)) / 10000);
}

export interface CrewMemberPoints {
  employeeId: number;
  points: number;
}

export function splitByPoints(pool: Cents, crew: CrewMemberPoints[]): { employeeId: number; amount: Cents }[] {
  if (crew.length === 0) return [];
  const amounts = apportion(pool, crew.map((c) => roundHalfUp(c.points * 100)));
  return crew.map((c, i) => ({ employeeId: c.employeeId, amount: amounts[i] }));
}


/** Percentagem de um valor em cêntimos, arredondada ao cêntimo (meio para cima) — aritmética inteira. */
export function percentOf(cents: Cents, pct: number): Cents {
  return Math.floor((cents * roundHalfUp(pct * 100) + 5000) / 10000);
}

/** INSS do trabalhador e da entidade; as percentagens vêm dos parâmetros EMS_INSS_EMPLOYEE_PCT e EMS_INSS_EMPLOYER_PCT. */
export function inss(gross: Cents, employeePct: number, employerPct: number): { employee: Cents; employer: Cents } {
  return { employee: percentOf(gross, employeePct), employer: percentOf(gross, employerPct) };
}

/** Escalão do IRT Grupo A (cêntimos; taxa em pontos base: 24,5 % = 2450). */
export interface IrtBracket { lower: Cents; upper: Cents | null; fixed: Cents; rateBp: number; excess: Cents }

/** Escalão tal como a API o devolve (GET /api/v1/ems/irt — tabela de configuração ems.IRT_BRACKET, valores em Kz). */
export interface IrtBracketRow { validFrom: string; lowerAoa: number; upperAoa: number | null; fixedAoa: number; ratePct: number; excessOverAoa: number }

/**
 * Tabela do IRT em vigor numa data, construída a partir da tabela de configuração (ems.IRT_BRACKET).
 * Os escalões não estão no código: mudam por lei (ex.: Lei n.º 14/25) e são mantidos no EMS → Configuração → IRT.
 */
export function irtTable(rows: IrtBracketRow[], at: string): IrtBracket[] {
  const from = rows.map((r) => r.validFrom).filter((d) => d <= at).sort().at(-1);
  return rows.filter((r) => r.validFrom === from).sort((a, b) => a.lowerAoa - b.lowerAoa)
    .map((r) => ({ lower: Math.round(r.lowerAoa * 100), upper: r.upperAoa === null ? null : Math.round(r.upperAoa * 100),
      fixed: Math.round(r.fixedAoa * 100), rateBp: Math.round(r.ratePct * 100), excess: Math.round(r.excessOverAoa * 100) }));
}

/** IRT = parcela fixa + (matéria coletável − excesso) × taxa (Código do IRT, tabela da Lei n.º 14/25). */
export function irt(taxable: Cents, table: IrtBracket[]): Cents {
  if (taxable <= 0 || table.length === 0) return 0;
  const b = table.filter((x) => taxable > x.lower || x.lower === 0).sort((a, c) => c.lower - a.lower)[0];
  if (!b || (b.upper !== null && taxable > b.upper)) throw new DomainError([{ ruleId: 'EMS-RF-007', message: 'Tabela do IRT incompleta.' }]);
  return b.fixed + Math.floor(((taxable - b.excess) * b.rateBp + 5000) / 10000);
}

export interface Payslip { gross: Cents; inssEmployee: Cents; inssEmployer: Cents; taxable: Cents; irt: Cents; advances: Cents; net: Cents }

/** Recibo: matéria coletável = bruto − INSS do trabalhador; adiantamentos descontados até ao líquido disponível. */
export function payslip(gross: Cents, openAdvances: Cents, table: IrtBracket[], employeePct: number, employerPct: number): Payslip {
  if (gross < 0) throw new DomainError([{ ruleId: 'EMS-RF-007', message: 'O vencimento ilíquido não pode ser negativo.' }]);
  const ie = percentOf(gross, employeePct);
  const er = percentOf(gross, employerPct);
  const taxable = gross - ie;
  const tax = irt(taxable, table);
  const available = Math.max(gross - ie - tax, 0);
  const advances = Math.min(Math.max(openAdvances ?? 0, 0), available);
  return { gross, inssEmployee: ie, inssEmployer: er, taxable, irt: tax, advances, net: gross - ie - tax - advances };
}

/** Líquido = bruto − INSS trabalhador − IRT − adiantamentos. */
export function netPay(gross: Cents, irtCents: Cents, advances: Cents, employeePct: number): Cents {
  return gross - percentOf(gross, employeePct) - irtCents - advances;
}
