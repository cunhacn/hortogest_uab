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

/// <summary>Saídas do lote que não são vendas (UC-FSS-15, FSSR-007): tipo, quantidade, motivo, lote aberto e saídas até ao desembarcado.</summary>
public sealed class LotClosureItemRules : EntityRule<LotClosureItem>
{
    public static readonly string[] ItemTypes =
    [
        "CREW_SHARE",
        "SUPPORT_BOAT",
        "LOSS",
        "DONATION",
        "ADJUSTMENT",
    ];

    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<LotClosureItem> e,
        CancellationToken ct
    )
    {
        if (!e.Inserting())
            return;
        var m = e.Entity;
        var db = ctx.Db;
        var (lnd, prd) = (m.LciLndUid, m.LciPrdId);
        if (!ItemTypes.Contains(m.LciItemType))
            ctx.Fail("FSSR-007", "Tipo de saída inválido (as vendas saem pelos documentos).");
        if (m.LciItemType != "ADJUSTMENT" && m.LciBoxes <= 0)
            ctx.Fail("FSSR-007", "A quantidade tem de ser positiva.");
        if (m.LciItemType is "LOSS" or "ADJUSTMENT" && string.IsNullOrEmpty(m.LciReason))
            ctx.Fail("FSSR-007", "Perdas e ajustes exigem motivo.");
        if (await FssChecks.LotClosedAsync(db, lnd, ct))
            ctx.Fail("FSSR-015", "O lote está fechado: reabra-o para registar saídas.");
        if (ctx.Items.TryAdd(("FSSR-007", lnd, prd), true))
        {
            var landed = Math.Round(
                (
                    await ctx.ProjectedAsync(
                        db.LandingItem.Where(x =>
                            x.LniLndUid == lnd && x.LniPrdId == prd && !x.LniIsDeleted
                        ),
                        x => x.LniLndUid == lnd && x.LniPrdId == prd && !x.LniIsDeleted,
                        ct
                    )
                ).Sum(x => x.LniBoxes),
                3
            );
            var moved = await FssChecks.OutBoxesAsync(db, lnd, prd, ct);
            if (moved > landed)
                ctx.Fail(
                    "FSSR-007",
                    $"Saídas ({moved.Normalize()} caixas) excedem o desembarcado ({landed.Normalize()} caixas)."
                );
        }
    }
}
