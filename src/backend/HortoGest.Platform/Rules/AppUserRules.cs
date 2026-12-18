/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Platform.Rules;

/// <summary>PLT-RF-002: ninguém desativa a própria conta nem retira a si próprio o papel de Administrador.</summary>
public sealed class AppUserRules : EntityRule<AppUser>
{
    public const string Message =
        "Não pode desativar a sua própria conta nem retirar-se o papel de Administrador.";

    protected override ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<AppUser> e,
        CancellationToken ct
    )
    {
        if (
            e.State == EntityState.Modified
            && ctx.UserId is { } me
            && e.Entity.UsrId == me
            && RuleContext.Original(e, x => x.UsrIsActive)
            && !e.Entity.UsrIsActive
        )
            ctx.Fail("PLT-RF-002", Message);
        return ValueTask.CompletedTask;
    }
}
