/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fss.Rules;

/// <summary>FSS-RF-010: movimentos de caixa numa sessão aberta do próprio dispositivo.</summary>
public sealed class CashMovementRules : EntityRule<CashMovement>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<CashMovement> e,
        CancellationToken ct
    )
    {
        if (!e.Inserting())
            return;
        var m = e.Entity;
        var s = await ctx.Db.FindAsync<CashSession>([m.CsmCssUid], ct);
        if (s is null || (m.CsmOriginDevId is { } dev && s.CssDevId != dev))
            ctx.Fail("FSS-RF-010", "A sessão de caixa não pertence a este dispositivo.");
        if (s is not null && s.CssStatus != "OPEN")
            ctx.Fail("FSS-RF-010", "A sessão de caixa já está fechada.");
    }
}
