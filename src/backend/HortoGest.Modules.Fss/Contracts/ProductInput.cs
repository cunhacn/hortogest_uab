/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fss.Contracts;

public sealed record ProductInput(
    string Code,
    string Name,
    int? FishId,
    string Presentation,
    string UomCode,
    decimal? NominalWeightKg,
    int TaxRateId,
    string? ExemptionCode,
    bool IsActive = true
);
