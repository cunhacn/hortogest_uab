/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
/** Estimativa da produção a bordo por tanque (FPS-RF-002.d, FPL-020). */
import { DomainError, roundHalfEven, type RuleViolation } from '../shared/common.ts';

export interface TankEstimateInput {
  tankVolumeM3: number;
  fillPercent: number;
  kgPerM3: number;
  boxNominalKg: number;
}

export interface TankEstimate {
  volumeM3: number;
  weightKg: number;
  boxes: number;
}

/**
 * FPL-020: volume = capacidade × enchimento (3 casas), peso = volume × densidade (1 casa), caixas = peso ÷ caixa nominal
 * (1 casa); arredondamento bancário, como FishingRules.Tank (C#).
 */
export function estimateTank(i: TankEstimateInput): TankEstimate {
  if (i.fillPercent < 0 || i.fillPercent > 100) throw new DomainError([{ ruleId: 'FPL-020', message: 'O enchimento tem de estar entre 0 e 100%.' }]);
  const volumeM3 = roundHalfEven((i.tankVolumeM3 * i.fillPercent) / 100, 3);
  const weightKg = roundHalfEven(volumeM3 * i.kgPerM3, 1);
  return { volumeM3, weightKg, boxes: i.boxNominalKg > 0 ? roundHalfEven(weightKg / i.boxNominalKg, 1) : 0 };
}

export function volumeViolations(estimatedVolumeM3: number, tankVolumeM3: number): RuleViolation[] {
  return estimatedVolumeM3 > tankVolumeM3
    ? [{ ruleId: 'FPL-020', message: `Volume estimado (${estimatedVolumeM3} m³) excede o tanque (${tankVolumeM3} m³).` }]
    : [];
}
