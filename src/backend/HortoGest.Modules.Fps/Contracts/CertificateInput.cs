/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fps.Contracts;

public sealed record CertificateInput(
    int TypeId,
    string Number,
    string? IssuedBy,
    DateOnly? IssueDate,
    DateOnly ValidFrom,
    DateOnly ValidTo,
    int? AuthorizedGearId,
    string? AuthorizedArea,
    decimal? FeeAmount,
    string? FeeCurrency,
    bool IsActive = true
);
