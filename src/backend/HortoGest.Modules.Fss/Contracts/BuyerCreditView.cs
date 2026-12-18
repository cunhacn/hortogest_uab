/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fss.Contracts;

public sealed record BuyerCreditView(
    Guid Uid,
    string Code,
    string FullName,
    string? Nickname,
    string? TaxId,
    string? IdDocNo,
    string? Phone,
    string? Market,
    string Status,
    bool IsActive,
    bool CreditAuthorized,
    decimal CreditLimit,
    short CreditTermDays,
    decimal OpenAmount,
    decimal OverdueAmount,
    bool BlockedByOverdue,
    int RowVersion
)
{
    public decimal AvailableCredit =>
        CreditAuthorized && Status == "ACTIVE" && !BlockedByOverdue
            ? Math.Max(0, CreditLimit - OpenAmount)
            : 0;
}
