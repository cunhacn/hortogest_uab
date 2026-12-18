/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Ems.Rules;

/// <summary>EMS-RF-004: IBAN válido (ISO 13616), com banco e de uma só entidade.</summary>
public sealed class BankAccountRules : EntityRule<BankAccount>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<BankAccount> e,
        CancellationToken ct
    )
    {
        if (!e.Writing() || e.Entity.BkaIban is not { Length: > 0 } iban)
            return;
        var b = e.Entity;
        if (!Identifiers.IsValidIban(iban))
            ctx.Fail("EMS-RF-004", "IBAN inválido (ISO 13616).");
        if (b.BkaBnkId == 0)
            ctx.Fail("EMS-RF-004", "Indique o banco da conta.");
        var (id, cpy) = (b.BkaId, b.BkaCpyId ?? b.BkaCpy?.CpyId);
        if (
            await ctx
                .Db.BankAccount.AsNoTracking()
                .AnyAsync(o => o.BkaIban == iban && o.BkaId != id && o.BkaCpyId != cpy, ct)
        )
            ctx.Fail("EMS-RF-004", "Esse IBAN já pertence a outra entidade.");
    }
}
