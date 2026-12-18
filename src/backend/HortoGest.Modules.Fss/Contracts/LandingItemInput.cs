/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fss.Contracts;

public sealed record LandingItemInput(
    int ProductId,
    decimal Boxes,
    decimal? WeightKg,
    string? Grade
);
