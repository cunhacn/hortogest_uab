/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
/** Escala da tripulação — FPL-003 (repouso), FPL-004 (ativo), FPL-012 (ausências), FPL-021 (cédula marítima). */
import { dayNumber, HOUR_MS, overlaps, type RuleViolation } from '../shared/common.ts';

export interface Employee {
  id: number;
  status: 'ACTIVE' | 'ON_LEAVE' | 'SUSPENDED' | 'TERMINATED';
  isCrewCategory: boolean;
  seafarerBookExpiry?: Date;
}

export interface Trip {
  uid: string;
  departure: Date;
  return: Date;
  status: 'PLANNED' | 'PENDING' | 'IN_PROGRESS' | 'COMPLETED' | 'CANCELLED';
}

export interface Absence {
  start: Date; // datas inclusivas
  end: Date;
}

export function assignmentViolations(
  emp: Employee,
  trip: Trip,
  otherTripsOfEmployee: Trip[],
  absences: Absence[],
  minRestHours = 12,
): RuleViolation[] {
  const out: RuleViolation[] = [];
  if (emp.status !== 'ACTIVE') out.push({ ruleId: 'FPL-004', message: `O empregado ${emp.id} não está ativo.` });
  const rest = minRestHours * HOUR_MS;
  for (const o of otherTripsOfEmployee) {
    if (o.uid === trip.uid || o.status === 'CANCELLED') continue;
    if (overlaps(new Date(o.departure.getTime() - rest), new Date(o.return.getTime() + rest), trip.departure, trip.return)) {
      out.push({ ruleId: 'FPL-003', message: `Conflito com a pesca ${o.uid} (sobreposição ou repouso inferior a ${minRestHours} h).` });
    }
  }
  const tStart = dayNumber(trip.departure);
  const tEnd = dayNumber(trip.return);
  if (absences.some((a) => dayNumber(a.start) <= tEnd && tStart <= dayNumber(a.end))) {
    out.push({ ruleId: 'FPL-012', message: 'O empregado tem uma ausência registada no período.' });
  }
  if (emp.isCrewCategory && (!emp.seafarerBookExpiry || dayNumber(emp.seafarerBookExpiry) < tEnd)) {
    out.push({ ruleId: 'FPL-021', message: 'Cédula marítima em falta ou caducada na data da pesca.' });
  }
  return out;
}
