/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Security.Claims;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Identity;
using HortoGest.Infrastructure.Tenancy;
using HortoGest.Infrastructure.Tenancy.Catalog;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HortoGest.Platform.Security;

/// <summary>
/// Acrescenta à identidade os papéis de plt.USER_ROLE da empresa da sessão (com o âmbito por embarcação) e a indicação de
/// 2FA ativo. Executado em cada pedido autenticado (cookie ou bearer). Sem empresa, com uma empresa diferente da sessão
/// ou com o acesso à empresa suspenso no catálogo, a identidade fica sem papéis (e o pedido é recusado pelas políticas).
/// </summary>
public sealed class HortoGestClaimsTransformation(
    IServiceProvider sp,
    ITenantContext tenant,
    TenantStore store,
    UserManager<AppIdentityUser> users
) : IClaimsTransformation
{
    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (
            principal.Identity is not ClaimsIdentity { IsAuthenticated: true } id
            || id.HasClaim(c => c.Type == Claims.Mfa)
        )
            return principal;
        if (principal.UserId() is not { } uid)
            return principal;
        if (principal.TenantCode() is not { Length: > 0 } code)
            return principal; // token sem empresa (anterior ao multi-tenant)
        if (
            tenant.Source is null or "DEFAULT"
            && !string.Equals(tenant.Tenant?.Code, code, StringComparison.OrdinalIgnoreCase)
            && await store.FindAsync(code) is { IsActive: true } fromSession
        )
            tenant.Set(fromSession, "SESSION");
        var t = tenant.Tenant;
        if (t is null || !string.Equals(t.Code, code, StringComparison.OrdinalIgnoreCase))
            return principal;
        if (await store.MembershipAsync(t.Id, uid) != "ACTIVE")
            return principal;
        var user = await users.FindByIdAsync(uid.ToString());
        var db = sp.GetRequiredService<HortoGestDbContext>();
        var app = await db.AppUser.AsNoTracking().FirstOrDefaultAsync(u => u.UsrId == uid);
        if (user is null || app is null || !app.UsrIsActive)
            return principal;
        var clone = new ClaimsIdentity(id);
        clone.AddClaim(new Claim(Claims.Mfa, user.TwoFactorEnabled ? "true" : "false"));
        clone.AddClaim(new Claim(Claims.DisplayName, app.UsrDisplayName));
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var roles = await db
            .UserRole.AsNoTracking()
            .Where(r => r.UrsUsrId == uid && (r.UrsValidTo == null || r.UrsValidTo >= today))
            .ToListAsync();
        foreach (var r in roles)
        {
            if (!clone.HasClaim(ClaimTypes.Role, r.UrsRolCode))
                clone.AddClaim(new Claim(ClaimTypes.Role, r.UrsRolCode));
            if (r.UrsVslId is { } v)
                clone.AddClaim(new Claim(Claims.Vessel, $"{r.UrsRolCode}:{v}"));
        }
        return new ClaimsPrincipal(clone);
    }
}
