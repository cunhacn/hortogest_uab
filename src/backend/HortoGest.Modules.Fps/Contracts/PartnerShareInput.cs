/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fps.Contracts;

public sealed record PartnerShareInput(
    int PartnerId,
    decimal SharePercent,
    decimal? CapitalAmount,
    string? CapitalCurrency,
    DateOnly StartDate
);
