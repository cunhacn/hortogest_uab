/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fss.Contracts;

public sealed record ReceiptRequest(
    Guid Uid,
    Guid BuyerUid,
    decimal Amount,
    string Method,
    string? Reference = null,
    IReadOnlyList<AllocationRequest>? Allocations = null,
    Guid? CashSessionUid = null,
    int? SeriesId = null,
    int? Number = null,
    DateTime? IssuedAt = null,
    string? ClientChainHash = null,
    bool Contingency = false
);
