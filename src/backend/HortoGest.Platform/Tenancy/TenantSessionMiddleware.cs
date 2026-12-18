/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Security.Claims;
using HortoGest.Infrastructure.Tenancy;
using HortoGest.Infrastructure.Tenancy.Catalog;
using HortoGest.Platform.Security;
using Microsoft.AspNetCore.Http;

namespace HortoGest.Platform.Tenancy;

/// <summary>
/// Depois da autenticação: a sessão/token pertence a uma empresa (claim hg:tenant). Um pedido autenticado dirigido a
/// outra empresa é recusado (TENANT-MISMATCH); sem empresa no pedido, usa-se a da sessão.
/// </summary>
public sealed class TenantSessionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext http, ITenantContext ctx, TenantStore store)
    {
        if (
            http.User.Identity?.IsAuthenticated == true
            && http.User.FindFirstValue(Claims.Tenant) is { Length: > 0 } code
        )
        {
            if (
                ctx.Source is "SUBDOMAIN" or "HEADER"
                && !string.Equals(ctx.Tenant!.Code, code, StringComparison.OrdinalIgnoreCase)
            )
            {
                await TenantResolutionMiddleware.Reject(
                    http,
                    403,
                    "TENANT-MISMATCH",
                    "A sessão pertence a outra empresa. Entre novamente ou troque de empresa."
                );
                return;
            }
            if (
                ctx.Source is null or "DEFAULT"
                && !string.Equals(ctx.Tenant?.Code, code, StringComparison.OrdinalIgnoreCase)
            )
            {
                var t = await store.FindAsync(code, http.RequestAborted);
                if (t is null || !t.IsActive)
                {
                    await TenantResolutionMiddleware.Reject(
                        http,
                        403,
                        "TENANT-SUSPENDED",
                        "A empresa desta sessão não está disponível."
                    );
                    return;
                }
                ctx.Set(t, "SESSION");
            }
        }
        await next(http);
    }
}
