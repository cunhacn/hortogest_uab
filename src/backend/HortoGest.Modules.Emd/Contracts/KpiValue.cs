/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Emd.Contracts;

/// <summary>Valor de um indicador num período, com a meta em vigor e o estado (OK, WARNING, CRITICAL).</summary>
public sealed record KpiValue(
    string Code,
    string Name,
    string? Unit,
    string Direction,
    decimal? Value,
    decimal? Target,
    string? State
);
