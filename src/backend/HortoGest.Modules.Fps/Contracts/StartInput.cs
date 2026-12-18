/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fps.Contracts;

public sealed record StartInput(
    DateTime? DepartureAt,
    decimal FuelLitres,
    decimal? EngineHours,
    IReadOnlyList<PresenceInput> Presences,
    string? RiskOverrideReason
);
