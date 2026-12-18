/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fss.Contracts;

public sealed record PriceInput(
    int ProductId,
    decimal UnitPrice,
    decimal? MinUnitPrice,
    DateTime? ValidFrom,
    Guid? LandingUid
);
