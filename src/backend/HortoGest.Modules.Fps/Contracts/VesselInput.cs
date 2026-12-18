/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fps.Contracts;

public sealed record VesselInput(
    string? ImoNo,
    string Name,
    string RegistrationNo,
    int? RegistryPortId,
    string FlagCountry,
    string? Callsign,
    string? Mmsi,
    int VesselTypeId,
    int? MainGearId,
    string? HullMaterial,
    decimal LengthOverallM,
    decimal BreadthM,
    decimal? DepthM,
    decimal? GrossTonnage,
    decimal? NetTonnage,
    short? YearBuilt,
    string? BuilderName,
    int EngineTypeId,
    decimal? EnginePowerKw,
    decimal? FishHoldCapacityM3,
    short? CrewCapacity,
    int OwnerId,
    int? OperatorId,
    decimal TotalCost,
    string CostCurrency,
    int? LifecycleId,
    int? StatusId
);
