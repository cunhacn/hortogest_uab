/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using Microsoft.AspNetCore.Builder;

namespace HortoGest.Platform.Tenancy;

public static class TenancyPipeline
{
    /// <summary>Use antes de UseAuthentication.</summary>
    public static IApplicationBuilder UseTenantResolution(this IApplicationBuilder app) =>
        app.UseMiddleware<TenantResolutionMiddleware>();

    /// <summary>Use depois de UseAuthentication e antes de UseAuthorization.</summary>
    public static IApplicationBuilder UseTenantSession(this IApplicationBuilder app) =>
        app.UseMiddleware<TenantSessionMiddleware>();
}
