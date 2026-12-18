/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Expense = HortoGest.Infrastructure.Data.Entities.Ems.Expense;

namespace HortoGest.Modules.Ems.Rules;

/// <summary>Decisões de aprovação: segregação de funções e motivo da rejeição (EMSR-002/003) e só de acréscimo (PLTR-004).</summary>
public sealed class ExpenseApprovalRules : EntityRule<ExpenseApproval>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<ExpenseApproval> e,
        CancellationToken ct
    )
    {
        if (e.Updating() || e.Deleting())
        {
            ctx.Fail(
                "PLTR-004",
                "EXPENSE_APPROVAL é só de acréscimo (alteração e eliminação não permitidas)."
            );
            return;
        }
        if (!e.Inserting())
            return;
        var a = e.Entity;
        if (a.EapDecision == "REJECTED" && string.IsNullOrWhiteSpace(a.EapComment))
            ctx.Fail("EMSR-002", "A rejeição exige motivo.");
        if (a.EapDecision == "REJECTED" && !a.EapIsFinal)
            ctx.Fail("EMSR-003", "A rejeição fecha a ronda de aprovação.");
        if ((await ctx.Db.FindAsync<Expense>([a.EapExpUid], ct))?.ExpSubmittedBy == a.EapUsrId)
            ctx.Fail("EMSR-002", "Quem submete não pode aprovar nem rejeitar a própria despesa.");
        var others = await ctx.ProjectedAsync(
            ctx.Db.ExpenseApproval.Where(o =>
                o.EapExpUid == a.EapExpUid && o.EapRound == a.EapRound && o.EapUsrId == a.EapUsrId
            ),
            o => o.EapExpUid == a.EapExpUid && o.EapRound == a.EapRound && o.EapUsrId == a.EapUsrId,
            ct
        );
        if (others.Any(o => !ReferenceEquals(o, a)))
            ctx.Fail(
                "EMSR-003",
                "O mesmo utilizador não pode aprovar dois níveis da mesma despesa."
            );
    }
}
