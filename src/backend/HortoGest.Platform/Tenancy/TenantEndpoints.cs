/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Tenancy;
using HortoGest.Infrastructure.Tenancy.Catalog;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Platform.Tenancy;

/// <summary>
/// Endpoints públicos (anónimos) usados pelo ecrã de entrada: empresa do subdomínio, diretório de empresas (opcional),
/// validação do código da empresa nas apps móveis e logótipo de cada empresa (PLT-RF-013, PLT-RF-014).
/// </summary>
public static class TenantEndpoints
{
    public static object Public(TenantInfo t) =>
        new
        {
            code = t.Code,
            name = t.Name,
            primaryColor = t.PrimaryColor,
            logoUrl = t.LogoUrl,
            hasLogo = t.HasLogo,
            locale = t.Locale,
            timeZone = t.TimeZone,
            status = t.Status,
        };

    public static void MapTenantInfo(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/tenant").WithTags("Empresas (público)").AllowAnonymous();

        // empresa já determinada pelo pedido (subdomínio ou X-Tenant); 204 = o utilizador tem de escolher
        g.MapGet("/current", (ITenantContext ctx, TenantStore store) =>
            ctx.Tenant is { } t
                ? Results.Ok(
                    new
                    {
                        tenant = Public(t),
                        source = ctx.Source,
                        directory = store.PublicDirectory,
                    }
                )
                : Results.Ok(
                    new
                    {
                        tenant = (object?)null,
                        source = (string?)null,
                        directory = store.PublicDirectory,
                    }
                )
        );

        // diretório de empresas para o seletor (desligado por omissão; com subdomínios não é necessário)
        g.MapGet("/directory", async (TenantStore store, CancellationToken ct) =>
            store.PublicDirectory
                ? Results.Ok((await store.ListAsync(true, ct)).Select(Public))
                : Results.NotFound()
        );

        g.MapGet("/{code}", async (string code, TenantStore store, CancellationToken ct) =>
            await store.FindAsync(code.Trim(), ct) is { } t
            && t.Status is TenantStatus.Active or TenantStatus.Suspended
                ? Results.Ok(Public(t))
                : Results.Problem(
                    statusCode: 404,
                    title: "Empresa desconhecida. Verifique o código da empresa."
                )
        );

        g.MapGet(
            "/{code}/logo",
            async (
                string code,
                HttpContext http,
                IDbContextFactory<CatalogDbContext> catalog,
                CancellationToken ct
            ) =>
            {
                await using var db = await catalog.CreateDbContextAsync(ct);
                var logo = await db
                    .CompanyBranding.AsNoTracking()
                    .Where(b => b.Tenant.TntCode == code.ToLowerInvariant() && b.TbrLogo != null)
                    .Select(b => new
                    {
                        TntLogo = b.TbrLogo,
                        TntLogoMime = b.TbrLogoMime,
                        TntLogoUpdatedAt = b.TbrLogoUpdatedAt,
                    })
                    .FirstOrDefaultAsync(ct);
                if (logo is null)
                    return Results.NotFound();
                var etag = $"\"{logo.TntLogoUpdatedAt?.Ticks ?? 0}\"";
                if (http.Request.Headers.IfNoneMatch.ToString() == etag)
                    return Results.StatusCode(304);
                http.Response.Headers.ETag = etag;
                http.Response.Headers.CacheControl = "public, max-age=3600";
                http.Response.Headers["X-Content-Type-Options"] = "nosniff";
                if (logo.TntLogoMime == "image/svg+xml")
                    http.Response.Headers.ContentSecurityPolicy =
                        "default-src 'none'; style-src 'unsafe-inline'"; // SVG sem scripts
                return Results.File(logo.TntLogo!, logo.TntLogoMime!);
            }
        );
    }
}
