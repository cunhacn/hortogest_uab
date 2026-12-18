/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fss.Contracts;

public sealed record LandingInput(
    Guid? FishingUid,
    int? VesselId,
    int PortId,
    DateTime LandedAt,
    IReadOnlyList<LandingItemInput> Items,
    string? Remarks
);
