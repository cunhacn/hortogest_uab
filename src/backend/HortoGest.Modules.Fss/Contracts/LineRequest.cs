/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fss.Contracts;

public sealed record LineRequest(
    int ProductId,
    decimal Quantity,
    decimal? UnitPrice = null,
    decimal Discount = 0,
    Guid? PriceApprovedBy = null,
    string? SupervisorUsername = null,
    string? SupervisorPin = null,
    Guid? ReferenceLineUid = null
);
