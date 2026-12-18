/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Rules;
using HortoGest.Modules.Fss.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fss.Rules;

/// <summary>
/// Fecho do lote (UC-FSS-15): só fecha com toda a produção vendida ou abatida (FSSR-014); a reabertura (FSSR-015) exige
/// motivo e não é possível se o quinhão da pesca ou a distribuição de resultados do período já foram aprovados.
/// </summary>
public sealed class LotClosureRules : EntityRule<LotClosure>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<LotClosure> e,
        CancellationToken ct
    )
    {
        var c = e.Entity;
        var db = ctx.Db;
        var l = await db.FindAsync<Landing>([c.LclLndUid], ct);
        if (l is null)
            return;
        if (e.Inserting())
        {
            var bad = new List<string>();
            foreach (
                var i in (
                    await ctx.ProjectedAsync(
                        db.LandingItem.Where(x => x.LniLndUid == l.LndUid && !x.LniIsDeleted),
                        x => x.LniLndUid == l.LndUid && !x.LniIsDeleted,
                        ct
                    )
                )
                    .GroupBy(i => i.LniPrdId)
                    .OrderBy(g => g.Key)
            )
            {
                var left = Math.Round(
                    i.Sum(x => x.LniBoxes) - await FssChecks.OutBoxesAsync(db, l.LndUid, i.Key, ct),
                    1
                );
                if (left != 0)
                    bad.Add($"produto {i.Key}: {left.Normalize()} caixa(s)");
            }
            if (bad.Count > 0)
                ctx.Fail(
                    "FSSR-014",
                    $"O lote {l.LndCode} não pode ser fechado com produção por vender ou abater ({string.Join("; ", bad)})."
                );
            return;
        }
        if (
            e.Updating()
            && e.Changed(nameof(LotClosure.LclReopenedAt))
            && c.LclReopenedAt is not null
        )
        {
            if (string.IsNullOrWhiteSpace(c.LclReopenReason))
                ctx.Fail("FSSR-015", "Indique o motivo da reabertura do lote.");
            if (
                (
                    await ctx.ProjectedAsync(
                        db.LotReconciliation.Where(r => r.LrcLndUid == l.LndUid),
                        r => r.LrcLndUid == l.LndUid,
                        ct
                    )
                ).Count > 0
            )
                ctx.Fail(
                    "FSSR-015",
                    "O lote está reconciliado com a pesca: não pode ser reaberto."
                );
            var day = DateOnly.FromDateTime(l.LndLandedAt);
            if (
                l.LndFisUid is { } fis
                && await db.PayrollRun.AnyAsync(
                    r => r.PyrFisUid == fis && (r.PyrStatus == "APPROVED" || r.PyrStatus == "PAID"),
                    ct
                )
            )
                ctx.Fail(
                    "FSSR-015",
                    "O quinhão desta pesca já foi aprovado: anule o processamento antes de reabrir o lote."
                );
            if (
                l.LndVslId is { } vsl
                && await db.ProfitDistribution.AnyAsync(
                    p =>
                        p.PdsVslId == vsl
                        && (p.PdsStatus == "APPROVED" || p.PdsStatus == "PAID")
                        && p.PdsPeriodStart <= day
                        && p.PdsPeriodEnd >= day,
                    ct
                )
            )
                ctx.Fail(
                    "FSSR-015",
                    "Este lote está num período com distribuição de resultados aprovada aos sócios: não pode ser reaberto."
                );
        }
    }
}
