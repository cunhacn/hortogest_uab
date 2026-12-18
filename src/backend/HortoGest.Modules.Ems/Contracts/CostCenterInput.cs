/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Ems.Contracts;

public sealed record CostCenterInput(
    string Code,
    string Name,
    string CenterType,
    int? VesselId,
    bool IsActive = true
);
