/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Security.Claims;
using HortoGest.Infrastructure.Identity;
using HortoGest.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Identity;

namespace HortoGest.Platform.Security;

/// <summary>Grava no cookie/token a empresa em que o utilizador entrou (claim hg:tenant).</summary>
public sealed class TenantClaimsPrincipalFactory(
    UserManager<AppIdentityUser> users,
    Microsoft.Extensions.Options.IOptions<IdentityOptions> options,
    ITenantContext tenant
) : UserClaimsPrincipalFactory<AppIdentityUser>(users, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppIdentityUser user)
    {
        var id = await base.GenerateClaimsAsync(user);
        if (tenant.Tenant is { } t)
            id.AddClaim(new Claim(Claims.Tenant, t.Code));
        return id;
    }
}
