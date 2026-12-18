/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Fss.Rules;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fss.Services;

/// <summary>
/// UC-FSS-02 — sessões de caixa e movimentos que não são vendas (fss.CASH_SESSION, fss.CASH_MOVEMENT; FSS-RF-010, FSSR-011):
/// abertura, fecho com o numerário contado e validação. O esperado e a diferença não são gravados: esperado = fundo +
/// recebimentos em numerário + entradas − saídas (vw_cash_session_balance, ADR-FSS-02).
/// </summary>
[UseCase("UC-FSS-02")]
[Owns(typeof(CashSession))]
[Owns(typeof(CashMovement))]
public sealed class CashSessionService(HortoGestDbContext context, SystemParameters par)
    : OwnerService(context)
{
    private HortoGestDbContext db => Db;

    public Task<long> ExpectedCentsAsync(Guid uid, decimal openingFloat, CancellationToken ct) =>
        CashSessionRules.ExpectedCentsAsync(db, uid, openingFloat, ct);

    public async Task<object?> SummaryAsync(Guid uid, CancellationToken ct = default)
    {
        var s = await db
            .CashSession.AsNoTracking()
            .Where(c => c.CssUid == uid)
            .Select(c => new
            {
                uid = c.CssUid,
                device = c.CssDev.DevName,
                operatorName = c.CssOperatorUsr.UsrDisplayName,
                openedAt = c.CssOpenedAt,
                closedAt = c.CssClosedAt,
                openingFloat = c.CssOpeningFloat,
                counted = c.CssCountedCash,
                status = c.CssStatus,
                remarks = c.CssRemarks,
                verifiedAt = c.CssVerifiedAt,
                verifiedBy = c.CssVerifiedByNavigation != null
                    ? c.CssVerifiedByNavigation.UsrDisplayName
                    : null,
                landing = c.CssLndU != null ? c.CssLndU.LndCode : null,
            })
            .FirstOrDefaultAsync(ct);
        if (s is null)
            return null;
        var expected = SalesDocumentService.Kz(await ExpectedCentsAsync(uid, s.openingFloat, ct));
        var session = new
        {
            s.uid,
            s.device,
            s.operatorName,
            s.openedAt,
            s.closedAt,
            s.openingFloat,
            expected = s.closedAt is null ? (decimal?)null : expected,
            s.counted,
            difference = s.counted is { } c && s.closedAt is not null
                ? c - expected
                : (decimal?)null,
            s.status,
            s.remarks,
            s.verifiedAt,
            s.verifiedBy,
            s.landing,
        };
        var byMethod = (
            await db
                .Payment.AsNoTracking()
                .Where(p =>
                    p.PayCssUid == uid
                    && p.PayStatus != "REVERSED"
                    && (p.PayReceiptSdcU == null || p.PayReceiptSdcU.StatusView!.DocStatus == "N")
                )
                .Include(p => p.PayPmt)
                .ToListAsync(ct)
        )
            .GroupBy(p => p.PayPmt.PmtName)
            .Select(g => new
            {
                method = g.Key,
                count = g.Count(),
                amount = g.Sum(p => p.PayAmount),
            })
            .ToList();
        var movements = await db
            .CashMovement.AsNoTracking()
            .Where(m => m.CsmCssUid == uid && !m.CsmIsDeleted)
            .OrderBy(m => m.CsmOccurredAt)
            .Select(m => new
            {
                uid = m.CsmUid,
                direction = m.CsmDirection,
                amount = m.CsmAmount,
                reason = m.CsmReason,
                at = m.CsmOccurredAt,
            })
            .ToListAsync(ct);
        var documents = await db
            .SalesDocument.AsNoTracking()
            .Where(d =>
                d.Payment.Any(p => p.PayCssUid == uid)
                || (
                    d.SdcOriginDevId != null
                    && d.SdcPaymentTerms == "CREDIT"
                    && d.SdcSystemEntryAt >= s.openedAt
                    && (s.closedAt == null || d.SdcSystemEntryAt <= s.closedAt)
                )
            )
            .OrderBy(d => d.SdcSystemEntryAt)
            .Select(d => new
            {
                uid = d.SdcUid,
                documentNo = d.StatusView!.DocumentNo,
                type = d.SdcDocType,
                status = d.StatusView.DocStatus,
                customer = d.SdcCustomerName,
                gross = d.SdcGrossTotal,
                agtStatus = d.StatusView.AgtStatus,
                contingency = d.StatusView.IsContingency == true,
            })
            .ToListAsync(ct);
        return new
        {
            session,
            expectedNow = expected,
            byMethod,
            movements,
            documents,
            tolerance = await par.DecimalAsync("FSS_CASH_DIFF_TOLERANCE", 500, ct),
        };
    }

    public async Task VerifyAsync(
        Guid uid,
        string? remarks,
        Guid user,
        CancellationToken ct = default
    )
    {
        // justificação acima da tolerância: regra FSSR-011 (CashSessionRules)
        var s = await db.CashSession.FirstOrDefaultAsync(c => c.CssUid == uid, ct)
            ?? throw SalesDocumentService.Missing("Sessão de caixa");
        if (s.CssStatus != "CLOSED")
            throw new DomainException([
                new("FSS-RF-010", "Só sessões fechadas podem ser validadas."),
            ]);
        if (!string.IsNullOrWhiteSpace(remarks))
            s.CssRemarks = string.IsNullOrWhiteSpace(s.CssRemarks)
                ? remarks
                : $"{s.CssRemarks} | {remarks}";
        s.CssStatus = "VERIFIED";
        s.CssVerifiedBy = user;
        s.CssVerifiedAt = DateTime.UtcNow;
        await SaveAsync(ct);
    }
}
