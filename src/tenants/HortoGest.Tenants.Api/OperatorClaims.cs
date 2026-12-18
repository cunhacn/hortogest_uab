/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Security.Claims;
using HortoGest.Infrastructure.Identity;
using HortoGest.Infrastructure.Tenancy.Catalog;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Tenants.Api;

/// <summary>Operadores da plataforma: papéis OWNER, OPERATOR e SUPPORT (cat.PLATFORM_OPERATOR) e 2FA obrigatório.</summary>
public sealed class OperatorClaims(
    IDbContextFactory<CatalogDbContext> catalog,
    UserManager<AppIdentityUser> users
) : IClaimsTransformation
{
    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (
            principal.Identity is not ClaimsIdentity { IsAuthenticated: true } id
            || id.HasClaim(c => c.Type == Ops.OpRole)
        )
            return principal;
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var uid))
            return principal;
        await using var db = await catalog.CreateDbContextAsync();
        var op = await db
            .PlatformOperator.AsNoTracking()
            .FirstOrDefaultAsync(o => o.PloUsrId == uid && o.PloIsActive);
        var user = await users.FindByIdAsync(uid.ToString());
        if (op is null || user is null)
            return principal;
        var clone = new ClaimsIdentity(id);
        clone.AddClaim(new Claim(Ops.OpRole, op.PloRole));
        clone.AddClaim(new Claim(Ops.Mfa, user.TwoFactorEnabled ? "true" : "false"));
        return new ClaimsPrincipal(clone);
    }
}
