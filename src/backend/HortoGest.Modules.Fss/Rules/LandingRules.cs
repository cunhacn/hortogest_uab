/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Rules;
using HortoGest.Modules.Fss.Services;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fss.Rules;

/// <summary>Lotes (UC-FSS-03): o fecho e a reconciliação são factos próprios (LotClosureRules, LotReconciliationRules).</summary>
public sealed class LandingRules : EntityRule<Landing>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<Landing> e,
        CancellationToken ct
    )
    {
        if (!e.Updating())
            return;
        var l = e.Entity;
        // FSS-RF-008: um lote fechado não é alterado (reabra-o primeiro, FSSR-015)
        if (
            e.Changed(
                nameof(Landing.LndFisUid),
                nameof(Landing.LndVslId),
                nameof(Landing.LndPorId),
                nameof(Landing.LndLandedAt)
            ) && await FssChecks.LotClosedAsync(ctx.Db, l.LndUid, ct)
        )
            ctx.Fail("FSS-RF-008", "Só lotes abertos podem ser alterados.");
    }
}
