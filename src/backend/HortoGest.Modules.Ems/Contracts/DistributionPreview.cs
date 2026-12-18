/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Ems.Contracts;

public sealed record DistributionPreview(
    int VesselId,
    string Vessel,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    decimal Revenue,
    decimal Expenses,
    decimal Result,
    decimal Retained,
    decimal Distributable,
    decimal MaxDistributable,
    IReadOnlyList<SharePreview> Shares,
    IReadOnlyList<string> Warnings
);
