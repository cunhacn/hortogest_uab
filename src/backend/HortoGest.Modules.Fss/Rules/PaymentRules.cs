/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fss.Rules;

/// <summary>Recebimentos: meio e referência (FSS-RF-003/004), numerário com a caixa aberta (FSS-RF-010), recibos totalmente imputados (FSSR-009) (o desbloqueio do comprador que regulariza a dívida é calculado, FSSR-003).</summary>
public sealed class PaymentRules : EntityRule<Payment>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<Payment> e,
        CancellationToken ct
    )
    {
        if (!e.Inserting())
            return;
        var p = e.Entity;
        var m = await ctx.Db.FindAsync<PaymentMethod>([p.PayPmtId], ct);
        if (m is not { PmtIsActive: true })
            ctx.Fail("FSS-RF-003", "Meio de pagamento inválido.");
        if (m is { PmtRequiresReference: true } && string.IsNullOrEmpty(p.PayTransactionRef))
            ctx.Fail("FSS-RF-004", $"Indique a referência da transação ({m.PmtName}).");
        if (m is { PmtIsCash: true } && p.PayOriginDevId is not null && p.PayCssUid is null)
            ctx.Fail("FSS-RF-010", "Abra a caixa antes de receber em numerário.");
        if (p.PayAmount <= 0)
            ctx.Fail("FSSR-009", "O valor recebido tem de ser positivo.");
        // FSSR-009: o recibo é totalmente imputado às faturas em dívida
        if (
            p.PayReceiptSdcUid is { } r
            && await ctx.Db.FindAsync<SalesDocument>([r], ct) is { SdcDocType: "RC" }
        )
        {
            var me = p.PayUid;
            var used = Math.Round(
                (
                    await ctx.ProjectedAsync(
                        ctx.Db.PaymentAllocation.Where(a => a.PalPayUid == me && !a.PalIsDeleted),
                        a => a.PalPayUid == me && !a.PalIsDeleted,
                        ct
                    )
                ).Sum(a => a.PalAmount),
                2
            );
            if (used != Math.Round(p.PayAmount, 2))
                ctx.Fail(
                    "FSSR-009",
                    used < p.PayAmount
                        ? $"O valor recebido excede a dívida imputada em {Math.Round(p.PayAmount - used, 2).Normalize()} Kz."
                        : $"A soma das imputações ({used.Normalize()}) excede o valor recebido ({p.PayAmount.Normalize()})."
                );
        }
    }
}
