/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Ems.Rules;

/// <summary>EMS-RF-004: fornecedor com nome; empresas com NIF; NIF único entre fornecedores.</summary>
public sealed class CompanySupplierRules : EntityRule<CompanySupplier>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<CompanySupplier> e,
        CancellationToken ct
    )
    {
        if (!e.Writing())
            return;
        var s = e.Entity;
        var cpy = s.CsuCpy ?? await ctx.Db.FindAsync<Company>([s.CsuCpyId], ct);
        if (string.IsNullOrEmpty(cpy?.CpyName))
            ctx.Fail("EMS-RF-004", "Indique o nome do fornecedor.");
        if (cpy is { CpyPartyType: 'O' } && string.IsNullOrEmpty(cpy.CpyTaxId))
            ctx.Fail("EMS-RF-004", "Empresas fornecedoras têm de ter NIF.");
        if (cpy?.CpyTaxId is not { Length: > 0 } tax)
            return;
        var id = s.CsuId;
        var dup =
            await ctx
                .Db.CompanySupplier.AsNoTracking()
                .AnyAsync(o => o.CsuId != id && o.CsuCpy.CpyTaxId == tax, ct)
            || ctx.Db.ChangeTracker.Entries<CompanySupplier>()
                .Any(o =>
                    o.State == EntityState.Added
                    && !ReferenceEquals(o.Entity, s)
                    && (
                        o.Entity.CsuCpy?.CpyTaxId
                        ?? ctx.Db.ChangeTracker.Entries<Company>()
                            .FirstOrDefault(c => c.Entity.CpyId == o.Entity.CsuCpyId)
                            ?.Entity.CpyTaxId
                    ) == tax
                );
        if (dup)
            ctx.Fail("EMS-RF-004", $"Já existe um fornecedor com o NIF {tax}.");
    }
}
