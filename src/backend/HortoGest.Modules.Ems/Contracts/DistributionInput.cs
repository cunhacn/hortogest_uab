/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Ems.Contracts;

public sealed record DistributionInput(
    int VesselId,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    decimal RetainedAmount = 0,
    decimal? DistributableAmount = null,
    string? Remarks = null
);
