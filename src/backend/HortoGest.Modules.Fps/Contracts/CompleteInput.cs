/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fps.Contracts;

public sealed record CompleteInput(
    DateTime? ReturnAt,
    int LandingPortId,
    decimal FuelLitres,
    decimal? EngineHours,
    decimal? LogNm,
    IReadOnlyList<TankFillInput> Tanks,
    IReadOnlyList<AllocationInput>? Allocations,
    string? Remarks
);
