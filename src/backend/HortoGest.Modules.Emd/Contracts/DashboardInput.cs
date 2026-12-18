/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Emd.Contracts;

/// <summary>Painel pessoal ou partilhado com os seus elementos (UC-EMD-05).</summary>
public sealed record DashboardInput(
    string Name,
    bool IsShared,
    bool IsDefault,
    IReadOnlyList<DashboardWidgetInput> Widgets
);
