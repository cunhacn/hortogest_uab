/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Emd.Contracts;

/// <summary>Definição de um indicador do catálogo (UC-EMD-04a).</summary>
public sealed record KpiDefinitionInput(
    string Name,
    string Description,
    string Formula,
    string? UnitLabel,
    string Perspective,
    string IndicatorType,
    string Direction,
    string SourceView,
    bool IsActive = true,
    string? UomCode = null
);
