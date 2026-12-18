/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fps.Contracts;

public sealed record FishingInput(
    int VesselId,
    DateTime PlannedDepartureAt,
    DateTime PlannedReturnAt,
    int DeparturePortId,
    int? AreaId,
    int? TargetFishId,
    int? MasterEmployeeId,
    string? Remarks
);
