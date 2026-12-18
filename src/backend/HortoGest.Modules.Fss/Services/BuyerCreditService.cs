/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Ownership;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fss.Services;

/// <summary>
/// UC-FSS-09a — autorização de crédito pela Direção (fss.BUYER_CREDIT, ADR-FSS-02): limite, prazo e validade. Vale a
/// autorização mais recente em vigor; suspender o crédito é uma autorização com limite 0.
/// </summary>
[UseCase("UC-FSS-09a")]
[Owns(typeof(BuyerCredit))]
public sealed class BuyerCreditService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task<BuyerCredit> AuthorizeAsync(
        Guid buyer,
        bool authorized,
        decimal limit,
        short termDays,
        Guid? by,
        string? reason = null,
        CancellationToken ct = default
    )
    {
        if (!await Db.Buyer.AnyAsync(b => b.BuyUid == buyer, ct))
            throw SalesDocumentService.Missing("Comprador");
        var c = new BuyerCredit
        {
            BcrUid = Guid.CreateVersion7(),
            BcrBuyUid = buyer,
            BcrCreditLimit = authorized ? limit : 0,
            BcrTermDays = termDays,
            BcrValidFrom = SalesDocumentService.LocalDate(DateTime.UtcNow),
            BcrAuthorizedBy = by ?? Guid.Empty,
            BcrAuthorizedAt = DateTime.UtcNow,
            BcrReason = reason ?? (authorized ? null : "Crédito suspenso"),
        };
        Db.BuyerCredit.Add(c);
        await SaveAsync(ct);
        return c;
    }
}
