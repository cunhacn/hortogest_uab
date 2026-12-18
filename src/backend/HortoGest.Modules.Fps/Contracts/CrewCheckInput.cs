/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Modules.Fps.Services;

namespace HortoGest.Modules.Fps.Contracts;

public sealed record CrewCheckInput(
    Guid? FishingUid,
    DateTime PlannedDepartureAt,
    DateTime PlannedReturnAt,
    IReadOnlyList<EligibilityService.CrewMember> Crew
);
