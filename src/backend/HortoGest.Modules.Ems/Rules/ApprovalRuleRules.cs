/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Ems;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Rules;
using HortoGest.Platform.Security;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Ems.Rules;

/// <summary>EMSR-003: regra de aprovação válida.</summary>
public sealed class ApprovalRuleRules : EntityRule<ApprovalRule>
{
    protected override ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<ApprovalRule> e,
        CancellationToken ct
    )
    {
        if (e.Writing())
            foreach (
                var v in EmsRules.ApprovalRuleViolations(
                    e.Entity.AprApprovalLevel,
                    e.Entity.AprMinAmountAoa,
                    e.Entity.AprMaxAmountAoa,
                    e.Entity.AprApproverRole,
                    Roles.All
                )
            )
                ctx.Fail(v.RuleId, v.Message);
        return ValueTask.CompletedTask;
    }
}
