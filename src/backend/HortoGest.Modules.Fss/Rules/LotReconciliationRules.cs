/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fss.Rules;

/// <summary>Reconciliação (UC-FSS-10, FSS-RF-014): pesca concluída da mesma embarcação e lote equilibrado (tudo vendido ou abatido).</summary>
public sealed class LotReconciliationRules : EntityRule<LotReconciliation>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<LotReconciliation> e,
        CancellationToken ct
    )
    {
        if (!e.Inserting())
        {
            if (e.Writing() || e.Deleting())
                ctx.Fail("FSS-RF-014", "A reconciliação de um lote não pode ser alterada.");
            return;
        }
        var r = e.Entity;
        var db = ctx.Db;
        var l = await db.FindAsync<Landing>([r.LrcLndUid], ct);
        var f = await db.FindAsync<Fishing>([r.LrcFisUid], ct);
        if (l is null || f is null)
        {
            ctx.Fail("FSS-RF-014", "Lote ou pesca inexistente.");
            return;
        }
        if (
            await db
                .VwFishingStatus.AsNoTracking()
                .Where(s => s.FisUid == f.FisUid)
                .Select(s => s.Status)
                .FirstOrDefaultAsync(ct) != "COMPLETED"
        )
            ctx.Fail("FSS-RF-014", "Só pescas concluídas podem ser reconciliadas.");
        if (l.LndVslId is { } v && v != f.FisVslId)
            ctx.Fail("FSS-RF-014", "A pesca é de outra embarcação.");
        if (l.LndFisUid is { } lf && lf != f.FisUid)
            ctx.Fail("FSS-RF-014", "O lote foi desembarcado de outra pesca.");
        if (r.LrcDifferenceBoxes != 0)
            ctx.Fail(
                "FSS-RF-014",
                $"O lote {l.LndCode} não pode ser reconciliado com produção por vender ou abater ({r.LrcDifferenceBoxes.Normalize()} caixa(s))."
            );
    }
}
