/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Emd.Contracts;

/// <summary>Elemento de um painel: indicador, forma de apresentação (STAT, LINE, BAR, TABLE, GAUGE, MAP), posição e filtros (JSON).</summary>
public sealed record DashboardWidgetInput(
    string KpiCode,
    string Visual,
    string Layout,
    string? Filters
);
