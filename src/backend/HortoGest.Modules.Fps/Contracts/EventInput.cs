/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fps.Contracts;

public sealed record EventInput(
    int TypeId,
    string Description,
    string? DetailedDescription,
    bool IsPlanned,
    DateTime? PlannedStart,
    DateTime? PlannedEnd,
    DateTime? StartAt,
    DateTime? EndAt,
    decimal CostImpact,
    string? Currency,
    string? CostClass,
    Guid? FishingUid,
    decimal? Latitude,
    decimal? Longitude,
    string? ExtraData,
    MaintenanceInput? Maintenance
);
