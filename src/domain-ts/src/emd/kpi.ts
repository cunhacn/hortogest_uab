/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
/** Indicadores do EMD (definições em emd.KPI_DEFINITION). */
import { type Cents } from '../shared/common.ts';

export function cpue(catchKg: number, daysAtSea: number): number | null {
  return daysAtSea > 0 ? catchKg / daysAtSea : null;
}

export function margin(revenue: Cents, costs: Cents): { margin: Cents; marginPct: number | null } {
  const m = revenue - costs;
  return { margin: m, marginPct: revenue > 0 ? m / revenue : null };
}

export function costPerKg(costs: Cents, catchKg: number): number | null {
  return catchKg > 0 ? costs / catchKg : null;
}

export function fuelPerTonne(litres: number, catchKg: number): number | null {
  return catchKg > 0 ? litres / (catchKg / 1000) : null;
}

/** DSO pelo método de contagem simples: saldo em dívida / vendas a crédito do período × dias do período. */
export function dso(receivables: Cents, creditSales: Cents, periodDays: number): number | null {
  return creditSales > 0 ? (receivables / creditSales) * periodDays : null;
}

export function ratio(part: number, total: number): number | null {
  return total > 0 ? part / total : null;
}

export type KpiState = 'OK' | 'WARNING' | 'CRITICAL';

/** EMDR-003: estado face à meta, consoante o sentido desejável do indicador. */
export function kpiState(value: number, direction: 'UP' | 'DOWN', warning?: number, critical?: number): KpiState {
  const worse = (limit: number) => (direction === 'UP' ? value < limit : value > limit);
  if (critical !== undefined && worse(critical)) return 'CRITICAL';
  if (warning !== undefined && worse(warning)) return 'WARNING';
  return 'OK';
}
