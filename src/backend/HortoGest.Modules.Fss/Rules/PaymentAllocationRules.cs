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

/// <summary>FSSR-009: a imputação não excede a dívida da fatura nem o valor recebido, contando todas as imputações da gravação.</summary>
public sealed class PaymentAllocationRules : EntityRule<PaymentAllocation>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<PaymentAllocation> e,
        CancellationToken ct
    )
    {
        if (!e.Inserting())
            return;
        var a = e.Entity;
        if (
            ctx.Items.TryAdd(("FSSR-009", a.PalSdcUid), true)
            && await FssChecks.OpenBalanceAsync(ctx.Db, a.PalSdcUid, ct) is not >= 0
        )
            ctx.Fail("FSSR-009", "O valor imputado excede o valor em dívida da fatura.");
        if (
            ctx.Items.TryAdd(("FSSR-009-P", a.PalPayUid), true)
            && await ctx.Db.FindAsync<Payment>([a.PalPayUid], ct) is { } pay
        )
        {
            var pu = a.PalPayUid;
            var used = Math.Round(
                (
                    await ctx.ProjectedAsync(
                        ctx.Db.PaymentAllocation.Where(x => x.PalPayUid == pu && !x.PalIsDeleted),
                        x => x.PalPayUid == pu && !x.PalIsDeleted,
                        ct
                    )
                ).Sum(x => x.PalAmount),
                2
            );
            if (used > pay.PayAmount)
                ctx.Fail(
                    "FSSR-009",
                    $"A soma das imputações ({used.Normalize()}) excede o valor recebido ({pay.PayAmount.Normalize()})."
                );
        }
    }
}
