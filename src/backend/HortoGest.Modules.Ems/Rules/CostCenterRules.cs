/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Ems.Rules;

/// <summary>EMS-RF-005: centros de custo de embarcação indicam a embarcação.</summary>
public sealed class CostCenterRules : EntityRule<CostCenter>
{
    protected override ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<CostCenter> e,
        CancellationToken ct
    )
    {
        if (e.Writing() && e.Entity.CctCenterType == "VESSEL" && e.Entity.CctVslId is null)
            ctx.Fail("EMS-RF-005", "Centros de custo de embarcação exigem a embarcação.");
        return ValueTask.CompletedTask;
    }
}
