/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Fss;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Rules;
using HortoGest.Modules.Fss.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fss.Rules;

/// <summary>
/// Sessões de caixa (FSS-RF-010, FSSR-011): uma sessão aberta por dispositivo, operador = utilizador autenticado, fecho
/// com o numerário contado, esperado e diferença recalculados no servidor, justificação acima da tolerância e aviso ao
/// Financeiro; sessões fechadas não reabrem.
/// </summary>
public sealed class CashSessionRules : EntityRule<CashSession>
{
    /// <summary>Numerário esperado de uma sessão (cêntimos): fundo + recebimentos em numerário + entradas − saídas.</summary>
    public static async Task<long> ExpectedCentsAsync(
        HortoGestDbContext db,
        Guid uid,
        decimal openingFloat,
        CancellationToken ct
    )
    {
        var all = await db.ProjectedAsync(
            db.Payment.Where(p => p.PayCssUid == uid && p.PayStatus != "REVERSED"),
            p => p.PayCssUid == uid && p.PayStatus != "REVERSED",
            ct
        );
        var cancelled = await FssChecks.CancelledAsync(
            db,
            all.Select(p => p.PayReceiptSdcUid).OfType<Guid>().Distinct().ToList(),
            ct
        );
        var pays = all.Where(p => !(p.PayReceiptSdcUid is { } r && cancelled.Contains(r))).ToList();
        var cashIds = await db
            .PaymentMethod.AsNoTracking()
            .Where(m => m.PmtIsCash)
            .Select(m => m.PmtId)
            .ToListAsync(ct);
        var moves = await db.ProjectedAsync(
            db.CashMovement.Where(m => m.CsmCssUid == uid && !m.CsmIsDeleted),
            m => m.CsmCssUid == uid && !m.CsmIsDeleted,
            ct
        );
        var cash = pays.Where(p => cashIds.Contains(p.PayPmtId)).Sum(p => p.PayAmount);
        return Invoicing
            .CloseCash(
                SalesDocumentService.Cents(openingFloat),
                [
                    SalesDocumentService.Cents(cash),
                    SalesDocumentService.Cents(
                        moves.Where(m => m.CsmDirection == "IN").Sum(m => m.CsmAmount)
                    ),
                ],
                [
                    SalesDocumentService.Cents(
                        moves.Where(m => m.CsmDirection == "OUT").Sum(m => m.CsmAmount)
                    ),
                ],
                0,
                0
            )
            .Expected;
    }

    protected override ValueTask DeriveAsync(
        RuleContext ctx,
        EntityEntry<CashSession> e,
        CancellationToken ct
    )
    {
        if (
            e.Updating()
            && e.Old<string>(nameof(CashSession.CssStatus)) == "OPEN"
            && e.Entity.CssStatus == "CLOSED"
        )
            e.Entity.CssClosedAt ??= ctx.Now;
        return ValueTask.CompletedTask;
    }

    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<CashSession> e,
        CancellationToken ct
    )
    {
        var s = e.Entity;
        if (e.Inserting())
        {
            if (ctx.UserId is { } me && s.CssOperatorUsrId != me)
                ctx.Fail("FSS-RF-010", "O operador da sessão tem de ser o utilizador autenticado.");
            var (dev, uid) = (s.CssDevId, s.CssUid);
            if (
                (
                    await ctx.ProjectedAsync(
                        ctx.Db.CashSession.Where(x =>
                            x.CssDevId == dev && x.CssStatus == "OPEN" && x.CssUid != uid
                        ),
                        x => x.CssDevId == dev && x.CssStatus == "OPEN" && x.CssUid != uid,
                        ct
                    )
                ).Count > 0
            )
                ctx.Fail("FSS-RF-010", "Já existe uma sessão de caixa aberta neste dispositivo.");
            return;
        }
        if (!e.Updating() || !e.Changed(nameof(CashSession.CssStatus)))
            return;
        var old = e.Old<string>(nameof(CashSession.CssStatus));
        var tol = await ctx.ParamAsync("FSS_CASH_DIFF_TOLERANCE", 500, ct);
        // FSSR-011: fecho com o numerário contado e justificação acima da tolerância
        decimal? difference = s.CssCountedCash is { } counted
            ? counted
                - SalesDocumentService.Kz(
                    await ExpectedCentsAsync(ctx.Db, s.CssUid, s.CssOpeningFloat, ct)
                )
            : null;
        if (s.CssStatus is "CLOSED" or "VERIFIED")
        {
            if (s.CssStatus == "CLOSED" && s.CssCountedCash is null)
                ctx.Fail("FSSR-011", "Indique o numerário contado no fecho.");
            if (
                difference is { } diff
                && Math.Abs(diff) > tol
                && string.IsNullOrEmpty(s.CssRemarks)
            )
                ctx.Fail(
                    "FSSR-011",
                    $"Diferença de {Math.Round(diff, 2).Normalize()} Kz acima da tolerância ({tol.Normalize()} Kz): indique a justificação."
                );
        }
        // aviso ao Financeiro: diferença acima da tolerância
        if (old == "OPEN" && s.CssStatus == "CLOSED" && difference is { } d && Math.Abs(d) > tol)
            ctx.Warn(
                "FSSR-011-W",
                $"Fecho de caixa com diferença de {d.Normalize()} Kz: {s.CssRemarks}"
            );
        // FSS-RF-010: sessões fechadas não reabrem
        if (old is "CLOSED" or "VERIFIED" && !(old == "CLOSED" && s.CssStatus == "VERIFIED"))
            ctx.Fail("FSS-RF-010", "Uma sessão fechada não pode ser reaberta.");
    }
}
