/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fss.Contracts;

public sealed record IssueRequest(
    Guid Uid,
    string DocType,
    IReadOnlyList<LineRequest> Lines,
    Guid? BuyerUid = null,
    string? CustomerTaxId = null,
    string? CustomerName = null,
    Guid? LandingUid = null,
    Guid? FishingUid = null,
    IReadOnlyList<PaymentRequest>? Payments = null,
    Guid? ReferenceDocumentUid = null,
    string? Reason = null,
    Guid? CashSessionUid = null,
    int? SeriesId = null,
    int? Number = null,
    DateTime? IssuedAt = null,
    string? ClientChainHash = null,
    bool Contingency = false
);
