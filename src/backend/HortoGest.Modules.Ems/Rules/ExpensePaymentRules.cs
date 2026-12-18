/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Ems;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Rules;
using HortoGest.Modules.Ems.Services;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Expense = HortoGest.Infrastructure.Data.Entities.Ems.Expense;

namespace HortoGest.Modules.Ems.Rules;

/// <summary>Pagamentos de despesas: valor e meio de pagamento (EMS-RF-003); só despesas aprovadas e sem exceder o total (EMSR-004). A despesa fica paga pelo estado derivado.</summary>
public sealed class ExpensePaymentRules : EntityRule<ExpensePayment>
{
    private static async Task<decimal> PaidAsync(RuleContext ctx, Guid exp, CancellationToken ct) =>
        (
            await ctx.ProjectedAsync(
                ctx.Db.ExpensePayment.Where(p => p.EpyExpUid == exp && !p.EpyIsDeleted),
                p => p.EpyExpUid == exp && !p.EpyIsDeleted,
                ct
            )
        ).Sum(p => p.EpyAmount);

    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<ExpensePayment> e,
        CancellationToken ct
    )
    {
        if (!e.Inserting())
            return;
        var p = e.Entity;
        var pmt = await ctx.Db.FindAsync<PaymentMethod>([p.EpyPmtId], ct);
        if (p.EpyAmount <= 0)
            ctx.Fail("EMSR-004", "O valor do pagamento tem de ser positivo.");
        if (pmt is not { PmtIsActive: true })
            ctx.Fail("EMS-RF-003", "Meio de pagamento inválido.");
        if (pmt is { PmtRequiresReference: true } && string.IsNullOrEmpty(p.EpyReference))
            ctx.Fail("EMS-RF-003", $"Indique a referência ({pmt.PmtName}).");
        if (await ctx.Db.FindAsync<Expense>([p.EpyExpUid], ct) is not { } exp)
            return;
        var status = await EmsChecks.StatusAsync(ctx.Db, exp.ExpUid, ct);
        if (status is not (EmsRules.Approved or EmsRules.Paid))
            ctx.Fail("EMSR-004", $"Só despesas aprovadas podem ser pagas (estado atual {status}).");
        var paid = Math.Round(await PaidAsync(ctx, exp.ExpUid, ct), 2);
        if (paid > Math.Round(exp.ExpGrossAmount, 2))
            ctx.Fail(
                "EMSR-004",
                $"Pagamentos ({paid.Normalize()}) excedem o valor da despesa ({exp.ExpGrossAmount.Normalize()})."
            );
    }
}
