/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Platform.Rules;

/// <summary>Entidades (empresas e pessoas): telefone internacional E.164 (EMS-RF-004, FPS-RF-003) e nome dos fornecedores.</summary>
public sealed class CompanyRules : EntityRule<Company>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<Company> e,
        CancellationToken ct
    )
    {
        if (e.State is not (EntityState.Added or EntityState.Modified))
            return;
        var c = e.Entity;
        if (
            c.CpyPhone is { Length: > 0 } phone
            && !HortoGest.Domain.Shared.Identifiers.IsE164(phone)
        )
            ctx.Fail("EMS-RF-004", "Telefone em formato internacional (ex.: +244923000000).");
        if (
            e.State == EntityState.Modified
            && string.IsNullOrEmpty(c.CpyName)
            && await ctx.Db.CompanySupplier.AnyAsync(s => s.CsuCpyId == c.CpyId, ct)
        )
            ctx.Fail("EMS-SUP-NAME", "Indique o nome do fornecedor.");
    }
}
