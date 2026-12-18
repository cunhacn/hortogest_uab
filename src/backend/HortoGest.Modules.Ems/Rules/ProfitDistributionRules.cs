/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Ems.Rules;

/// <summary>EMSR-008: distribuição aprovada = soma das parcelas, aprovada por quem não a preparou, e depois imutável.</summary>
public sealed class ProfitDistributionRules : EntityRule<ProfitDistribution>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<ProfitDistribution> e,
        CancellationToken ct
    )
    {
        if (!e.Updating())
            return;
        var d = e.Entity;
        var old = e.Old<string>(nameof(ProfitDistribution.PdsStatus));
        if (d.PdsStatus == "APPROVED" && old == "DRAFT")
        {
            var id = d.PdsId;
            var parts = Math.Round(
                (
                    await ctx.ProjectedAsync(
                        ctx.Db.ProfitDistributionShare.Where(s => s.PdhPdsId == id),
                        s => s.PdhPdsId == id,
                        ct
                    )
                ).Sum(s => s.PdhAmountAoa),
                2
            );
            if (parts != Math.Round(d.PdsDistributableAoa, 2))
                ctx.Fail(
                    "EMSR-008",
                    $"A soma das parcelas ({parts.Normalize()}) difere do montante distribuível ({d.PdsDistributableAoa.Normalize()})."
                );
            if (d.PdsApprovedBy is null || d.PdsApprovedBy == d.PdsCreatedBy)
                ctx.Fail("EMSR-008", "A distribuição é aprovada por quem não a preparou.");
        }
        if (
            old is "APPROVED" or "PAID"
            && e.Changed(
                nameof(ProfitDistribution.PdsDistributableAoa),
                nameof(ProfitDistribution.PdsResultAoa)
            )
        )
            ctx.Fail("EMSR-008", "Uma distribuição aprovada não pode ser alterada.");
    }
}
