/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
/** Crédito às peixeiras e conta corrente — FSSR-001/002/003/009/012, aging. */
import { type Cents, dayNumber, DomainError, type RuleViolation } from '../shared/common.ts';

export interface Buyer {
  uid: string;
  creditAuthorized: boolean;
  creditLimit: Cents;
  status: 'ACTIVE' | 'BLOCKED';
  taxId?: string;
  idDocumentNo?: string;
}

export interface OpenItem {
  documentUid: string;
  documentDate: Date;
  dueDate: Date;
  open: Cents;
}

export function daysOverdue(item: OpenItem, today: Date): number {
  return Math.max(dayNumber(today) - dayNumber(item.dueDate), 0);
}

/** FSSR-001/002/003/012: venda a crédito (igual a Invoicing.CreditSaleViolations, C#). */
export function creditSaleViolations(b: Buyer, items: OpenItem[], amount: Cents, today: Date, blockOverdueDays = 15): RuleViolation[] {
  const open = items.reduce((a, i) => a + i.open, 0);
  const v: RuleViolation[] = [];
  if (!b.creditAuthorized || b.status !== 'ACTIVE') v.push({ ruleId: 'FSSR-001', message: 'Comprador não autorizado a comprar a crédito.' });
  if (!(b.taxId || b.idDocumentNo)) v.push({ ruleId: 'FSSR-012', message: 'Vendas a crédito exigem NIF ou documento de identificação.' });
  if (items.some((i) => dayNumber(today) - dayNumber(i.dueDate) > blockOverdueDays))
    v.push({ ruleId: 'FSSR-003', message: `Existem faturas vencidas há mais de ${blockOverdueDays} dias.` });
  if (open + amount > b.creditLimit)
    v.push({ ruleId: 'FSSR-002', message: `Limite de crédito excedido (disponível ${((b.creditLimit - open) / 100).toFixed(2)} Kz).` });
  return v;
}

export function availableCredit(b: Buyer, items: OpenItem[]): Cents {
  return Math.max(b.creditLimit - items.reduce((a, i) => a + i.open, 0), 0);
}

export interface Allocation {
  documentUid: string;
  amount: Cents;
}

/** FSSR-009: imputação FIFO (vencimento mais antigo primeiro, depois a data do documento), nunca acima do valor em dívida. */
export function allocateFifo(payment: Cents, items: OpenItem[]): { allocations: Allocation[]; unallocated: Cents } {
  if (!(payment > 0)) throw new DomainError([{ ruleId: 'FSSR-009', message: 'O recebimento tem de ser positivo.' }]);
  const sorted = items.map((it, k) => ({ it, k }))
    .sort((a, b) => dayNumber(a.it.dueDate) - dayNumber(b.it.dueDate) || dayNumber(a.it.documentDate) - dayNumber(b.it.documentDate) || a.k - b.k);
  let left = payment;
  const allocations: Allocation[] = [];
  for (const { it } of sorted) {
    const a = Math.min(left, it.open);
    if (a <= 0) continue;
    allocations.push({ documentUid: it.documentUid, amount: a });
    left -= a;
  }
  return { allocations, unallocated: left };
}

export interface Aging {
  notDue: Cents;
  d1_30: Cents;
  d31_60: Cents;
  d61_90: Cents;
  d90plus: Cents;
  total: Cents;
}

export function aging(items: OpenItem[], today: Date): Aging {
  const a: Aging = { notDue: 0, d1_30: 0, d31_60: 0, d61_90: 0, d90plus: 0, total: 0 };
  for (const i of items) {
    const d = daysOverdue(i, today);
    if (d === 0) a.notDue += i.open;
    else if (d <= 30) a.d1_30 += i.open;
    else if (d <= 60) a.d31_60 += i.open;
    else if (d <= 90) a.d61_90 += i.open;
    else a.d90plus += i.open;
    a.total += i.open;
  }
  return a;
}
