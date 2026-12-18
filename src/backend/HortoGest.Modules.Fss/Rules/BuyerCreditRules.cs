/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fss.Rules;

/// <summary>Crédito do comprador (UC-FSS-09a): identificação obrigatória (FSSR-012), limite positivo quando autorizado (FSS-RF-013) e prazo.</summary>
public sealed class BuyerCreditRules : EntityRule<BuyerCredit>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<BuyerCredit> e,
        CancellationToken ct
    )
    {
        if (!e.Writing())
            return;
        var c = e.Entity;
        if (c.BcrCreditLimit < 0)
            ctx.Fail("FSS-RF-013", "O limite de crédito não pode ser negativo.");
        if (c.BcrCreditLimit > 0)
        {
            var b = await ctx.Db.FindAsync<Buyer>([c.BcrBuyUid], ct);
            if (
                b is not null
                && string.IsNullOrEmpty(b.BuyTaxId)
                && string.IsNullOrEmpty(b.BuyIdDocNo)
            )
                ctx.Fail(
                    "FSSR-012",
                    "Para autorizar crédito o comprador tem de ter NIF ou documento de identificação."
                );
            if (c.BcrTermDays <= 0)
                ctx.Fail("FSS-RF-013", "Indique o prazo de pagamento.");
        }
        if (c.BcrValidTo is { } to && to < c.BcrValidFrom)
            ctx.Fail("FSS-RF-013", "O fim da validade é anterior ao início.");
    }
}
