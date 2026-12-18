/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Fps;

/// <summary>Limiares do risco meteorológico (parâmetros FPS_RISK_*).</summary>
public sealed record RiskThresholds(
    decimal AmberBeaufort = 5,
    decimal RedBeaufort = 6,
    decimal AmberWaveM = 1.8m,
    decimal RedWaveM = 2.5m
);
