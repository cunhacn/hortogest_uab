/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Modules.Fps.Services;

namespace HortoGest.Modules.Fps.Contracts;

public sealed record CrewInput(
    IReadOnlyList<EligibilityService.CrewMember> Crew,
    IReadOnlyList<SupportBoatInput>? SupportBoats,
    IReadOnlyList<VisitorInput>? Visitors
);
