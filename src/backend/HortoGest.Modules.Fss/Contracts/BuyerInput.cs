/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fss.Contracts;

public sealed record BuyerInput(
    string FullName,
    string? Nickname,
    short Sex,
    string? TaxId,
    int? IdDocumentTypeId,
    string? IdDocNo,
    string? Phone1,
    string? Phone2,
    string? MarketName,
    string? Subdivision,
    int? CompanyId,
    bool IsActive = true,
    Guid? Uid = null
);
