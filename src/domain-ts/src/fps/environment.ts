/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
/** Condições ambientais: escala de Beaufort (WMO) e classificação de risco da pesca (FPL-015, FPS-RF-006). */

import { roundHalfUp } from "../shared/common.ts";

/** Limites inferiores de cada força em nós (OMM, WMO-No. 8). */
const LIMITS = [0, 1, 4, 7, 11, 17, 22, 28, 34, 41, 48, 56, 64];

/** Força de Beaufort 0..12 (tabela da OMM), igual a FishingRules.Beaufort (C#). */
export function beaufortFromKnots(kn: number): number {
  if (kn < 0) throw new RangeError("velocidade negativa");
  const r = roundHalfUp(kn);
  return LIMITS.filter((l) => l <= r).length - 1;
}

export type RiskLevel = "GREEN" | "AMBER" | "RED";

export interface ForecastPoint {
  validAt: Date;
  windKn: number;
  gustKn?: number;
  waveHeightM: number;
}

export interface RiskParams {
  amberBeaufort: number;
  redBeaufort: number;
  amberWaveM: number;
  redWaveM: number;
}

export const DEFAULT_RISK: RiskParams = {
  amberBeaufort: 5,
  redBeaufort: 6,
  amberWaveM: 1.8,
  redWaveM: 2.5,
};

/** Risco da janela da pesca = pior risco das previsões entre a partida e o regresso (FPL-015; rajadas contam como vento). */
export function tripRisk(
  points: ForecastPoint[],
  from: Date,
  to: Date,
  p: RiskParams = DEFAULT_RISK
): RiskLevel {
  const within = points
    .filter((x) => x.validAt >= from && x.validAt <= to)
    .map((x) => ({
      bf: beaufortFromKnots(Math.max(x.windKn, x.gustKn ?? 0)),
      wave: x.waveHeightM,
    }));
  if (within.some((x) => x.bf >= p.redBeaufort || x.wave >= p.redWaveM))
    return "RED";
  if (within.some((x) => x.bf >= p.amberBeaufort || x.wave >= p.amberWaveM))
    return "AMBER";
  return "GREEN";
}

/** FPS-RF-006: há alerta se o risco piorar face ao registado ou for vermelho. */
export function shouldAlert(
  previous: RiskLevel | undefined,
  current: RiskLevel
): boolean {
  const rank = { GREEN: 0, AMBER: 1, RED: 2 } as const;
  return (
    current === "RED" ||
    (previous !== undefined && rank[current] > rank[previous])
  );
}
