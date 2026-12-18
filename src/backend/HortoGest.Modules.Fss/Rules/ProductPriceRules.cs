/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fss.Rules;

/// <summary>FSS-RF-009: preços não negativos e preço mínimo até ao preço de venda.</summary>
public sealed class ProductPriceRules : EntityRule<ProductPrice>
{
    protected override ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<ProductPrice> e,
        CancellationToken ct
    )
    {
        if (!e.Writing())
            return ValueTask.CompletedTask;
        var p = e.Entity;
        if (p.PrcUnitPrice < 0 || p.PrcMinUnitPrice < 0)
            ctx.Fail("FSS-RF-009", "Preços não podem ser negativos.");
        if (p.PrcMinUnitPrice is { } min && min > p.PrcUnitPrice)
            ctx.Fail("FSS-RF-009", "O preço mínimo não pode ser superior ao preço de venda.");
        return ValueTask.CompletedTask;
    }
}
