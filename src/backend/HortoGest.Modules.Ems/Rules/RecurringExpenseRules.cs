/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Ems;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Ems.Rules;

/// <summary>EMS-RF-006: despesa recorrente válida.</summary>
public sealed class RecurringExpenseRules : EntityRule<RecurringExpense>
{
    protected override ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<RecurringExpense> e,
        CancellationToken ct
    )
    {
        if (e.Writing())
            foreach (
                var v in EmsRules.RecurringViolations(
                    e.Entity.RexFrequency,
                    e.Entity.RexAmount,
                    e.Entity.RexNextDueDate,
                    e.Entity.RexEndDate
                )
            )
                ctx.Fail(v.RuleId, v.Message);
        return ValueTask.CompletedTask;
    }
}
