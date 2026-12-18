/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Rules;
using HortoGest.Modules.Fss.Services;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fss.Rules;

/// <summary>Linhas do lote (FSS-RF-008): só com o lote aberto, um produto por lote, quantidades não negativas e nunca abaixo das caixas que já saíram (FSSR-007).</summary>
public sealed class LandingItemRules : EntityRule<LandingItem>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<LandingItem> e,
        CancellationToken ct
    )
    {
        if (!e.Writing())
            return;
        var i = e.Entity;
        var db = ctx.Db;
        var (lnd, prd) = (i.LniLndUid, i.LniPrdId);
        if (await FssChecks.LotClosedAsync(db, lnd, ct))
            ctx.Fail("FSS-RF-008", "Só lotes abertos podem ser alterados.");
        var moved = await FssChecks.OutBoxesAsync(db, lnd, prd, ct);
        if (
            !i.LniIsDeleted
            && (
                await ctx.ProjectedAsync(
                    db.LandingItem.Where(x =>
                        x.LniLndUid == lnd && x.LniPrdId == prd && !x.LniIsDeleted
                    ),
                    x => x.LniLndUid == lnd && x.LniPrdId == prd && !x.LniIsDeleted,
                    ct
                )
            ).Count > 1
        )
            ctx.Fail("FSS-RF-008", "Cada produto só pode aparecer uma vez no lote.");
        if (i.LniBoxes < 0)
            ctx.Fail("FSS-RF-008", "Quantidades não podem ser negativas.");
        if (!i.LniIsDeleted && i.LniBoxes < moved)
            ctx.Fail("FSSR-007", $"Produto {prd}: já saíram {moved.Normalize()} caixas do lote.");
        if (i.LniIsDeleted && moved > 0)
            ctx.Fail("FSSR-007", $"Produto {prd} tem saídas e não pode ser retirado do lote.");
    }
}
