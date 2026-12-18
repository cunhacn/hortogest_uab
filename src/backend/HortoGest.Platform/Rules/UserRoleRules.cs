/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Infrastructure.Rules;
using HortoGest.Platform.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Platform.Rules;

public sealed class UserRoleRules : EntityRule<UserRole>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<UserRole> e,
        CancellationToken ct
    )
    {
        if (
            e.State != EntityState.Deleted
            || ctx.UserId is not { } me
            || e.Entity.UrsUsrId != me
            || e.Entity.UrsRolCode != Roles.Admin
        )
            return;
        var still = await ctx.ProjectedAsync(
            ctx.Db.UserRole.Where(r => r.UrsUsrId == me && r.UrsRolCode == Roles.Admin),
            r => r.UrsUsrId == me && r.UrsRolCode == Roles.Admin,
            ct
        );
        if (still.Count == 0)
            ctx.Fail("PLT-RF-002", AppUserRules.Message);
    }
}
