/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Ems;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Ems.Rules;

/// <summary>EMS-RF-007: a tabela do IRT de cada data começa em 0, é contínua, o último escalão não tem limite e as taxas estão entre 0 e 100 %.</summary>
public sealed class IrtBracketRules : EntityRule<IrtBracket>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<IrtBracket> e,
        CancellationToken ct
    )
    {
        if (!e.Writing())
            return;
        var from = e.Entity.ItbValidFrom;
        if (!ctx.Items.TryAdd(("EMS-RF-007", from), true))
            return; // uma vez por tabela em cada gravação
        var all = await ctx.ProjectedAsync(
            ctx.Db.IrtBracket.Where(b => b.ItbValidFrom == from),
            b => b.ItbValidFrom == from,
            ct
        );
        foreach (
            var v in EmsRules.IrtTableViolations(
                all.Select(b => (b.ItbLowerAoa, b.ItbUpperAoa, b.ItbRatePct)).ToList()
            )
        )
            ctx.Fail(v.RuleId, v.Message);
    }
}
