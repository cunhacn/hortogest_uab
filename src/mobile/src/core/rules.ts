/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Regras de bordo verificadas sem rede — as mesmas do servidor (HortoGest.Domain.Fps.FishingRules), que revalida sempre
// na sincronização: src/domain-ts.
import type { RuleViolation } from "../../../shared/core/types";
import {
  completionViolations,
  startViolations,
} from "../../../domain-ts/src/fps/fishing.ts";
import { estimateTank } from "../../../domain-ts/src/fps/production.ts";
export type { RuleViolation };
export { offlineSessionValid } from "../../../shared/core/offline";

/** FPL-020: estimativa de produção de um porão a partir do % de enchimento. */
export function tankEstimate(
  volumeM3: number,
  fillPercent: number,
  kgPerM3: number,
  boxKg: number
) {
  return estimateTank({
    tankVolumeM3: volumeM3,
    fillPercent,
    kgPerM3,
    boxNominalKg: boxKg,
  });
}

export interface CrewPresence {
  employeeId: number;
  canBeMaster: boolean;
  present: boolean | null;
}

/** FPL-013 (mestre presente, presenças confirmadas, tripulação mínima) e FPL-011 (lotação). */
export function startCheck(
  crew: CrewPresence[],
  visitors: number,
  capacity: number | null,
  minCrew: number
): RuleViolation[] {
  return startViolations(crew, visitors, capacity, minCrew);
}

/** FPL-014: dados mínimos para finalizar (leitura de combustível, produção registada, regresso depois da partida). */
export function finishCheck(
  finalFuelLitres: number | null,
  productionRecorded: boolean,
  departure: string | null,
  returnAt: string | null
): RuleViolation[] {
  const fuel =
    finalFuelLitres === null || Number.isNaN(finalFuelLitres)
      ? undefined
      : finalFuelLitres;
  return completionViolations({
    finalFuelLitres: fuel,
    estimatedCatchKg: productionRecorded ? 0 : undefined,
    actualDeparture: departure ? new Date(departure) : undefined,
    actualReturn: returnAt ? new Date(returnAt) : undefined,
  });
}

/** FPL-015: com risco vermelho é obrigatório registar a autorização do gestor. */
export function riskCheck(
  riskLevel: string | null,
  authorization: string | null | undefined
): RuleViolation[] {
  return riskLevel === "RED" && !authorization?.trim()
    ? [
        {
          ruleId: "FPL-015",
          message:
            "Risco meteorológico vermelho: registe a autorização do gestor.",
        },
      ]
    : [];
}
