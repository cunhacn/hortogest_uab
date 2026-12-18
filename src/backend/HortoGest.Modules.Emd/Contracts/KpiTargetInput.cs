/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Emd.Contracts;

/// <summary>Meta de um indicador num período, global ou de uma embarcação, com limites de aviso e crítico (UC-EMD-04b).</summary>
public sealed record KpiTargetInput(
    string KpiCode,
    int? VesselId,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    decimal TargetValue,
    decimal? WarningValue,
    decimal? CriticalValue
);
