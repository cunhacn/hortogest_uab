/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
/** Operação na doca — balanço do lote (FSSR-007), preço mínimo (FSSR-006) e fecho de caixa (FSSR-011). Igual a Invoicing (C#). */
import { type Cents, type RuleViolation } from '../shared/common.ts';

export function movementViolations(landedBoxes: number, alreadyMovedBoxes: number, newBoxes: number): RuleViolation[] {
  if (newBoxes <= 0) return [{ ruleId: 'FSSR-007', message: 'A quantidade tem de ser positiva.' }];
  if (alreadyMovedBoxes + newBoxes > landedBoxes)
    return [{ ruleId: 'FSSR-007', message: `Saídas (${alreadyMovedBoxes + newBoxes}) excedem o desembarcado (${landedBoxes}).` }];
  return [];
}

export function priceViolations(unitPrice: Cents, minUnitPrice: Cents | undefined, supervisorApproved: boolean): RuleViolation[] {
  return minUnitPrice !== undefined && minUnitPrice !== null && unitPrice < minUnitPrice && !supervisorApproved
    ? [{ ruleId: 'FSSR-006', message: 'Preço abaixo do mínimo exige autorização do supervisor.' }]
    : [];
}

export interface CashClose {
  expected: Cents;
  difference: Cents;
  requiresJustification: boolean;
}

/** FSSR-011: esperado = fundo + entradas − saídas; diferença = contado − esperado; acima da tolerância exige justificação. */
export function closeCash(openingFloat: Cents, cashIn: Cents[], cashOut: Cents[], counted: Cents, tolerance: Cents): CashClose {
  const expected = openingFloat + cashIn.reduce((a, b) => a + b, 0) - cashOut.reduce((a, b) => a + b, 0);
  return { expected, difference: counted - expected, requiresJustification: Math.abs(counted - expected) > tolerance };
}
