/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Tenancy;
using HortoGest.Infrastructure.Tenancy.Catalog;
using Microsoft.AspNetCore.Http;

namespace HortoGest.Platform.Tenancy;

/// <summary>
/// Resolução da empresa do pedido (ADR-020), antes da autenticação:
/// 1) subdomínio de <c>HortoGest:Tenancy:BaseDomain</c> (hortomar.hortogest.ao → empresa com SUBDOMAIN=hortomar);
/// 2) cabeçalho <c>X-Tenant</c> (apps móveis e web em localhost, com o código da empresa);
/// 3) (depois da autenticação) a empresa gravada na sessão/token — claim <c>hg:tenant</c>;
/// 4) <c>HortoGest:Tenancy:DefaultTenant</c> (só desenvolvimento/instalação de empresa única).
/// Empresa inexistente → 404; suspensa → 403 (exceto os endpoints públicos /tenant/*).
/// </summary>
public sealed class TenantResolutionMiddleware(RequestDelegate next)
{
    public const string Header = "X-Tenant";

    public async Task InvokeAsync(HttpContext http, ITenantContext ctx, TenantStore store)
    {
        var path = http.Request.Path;
        var publicPath =
            path.StartsWithSegments("/tenant")
            || path.StartsWithSegments("/health")
            || path.StartsWithSegments("/openapi");
        TenantInfo? t = null;
        string? source = null;
        string? asked = null;

        if (
            store.BaseDomain is { Length: > 0 } bd
            && SubdomainOf(http.Request.Host.Host, bd) is { } sub
        )
        {
            asked = sub;
            source = "SUBDOMAIN";
            t = await store.FindBySubdomainAsync(sub, http.RequestAborted);
        }
        else if (http.Request.Headers[Header].ToString() is { Length: > 0 } code)
        {
            asked = code;
            source = "HEADER";
            t = await store.FindAsync(code.Trim(), http.RequestAborted);
        }

        if (asked is not null && t is null)
        {
            if (publicPath)
            {
                await next(http);
                return;
            }
            await Reject(
                http,
                404,
                "TENANT-NOT-FOUND",
                "Empresa desconhecida. Verifique o código da empresa."
            );
            return;
        }
        if (t is not null)
        {
            if (!t.IsActive && !publicPath)
            {
                await Reject(
                    http,
                    403,
                    "TENANT-SUSPENDED",
                    $"A empresa {t.Name} está {(t.Status == TenantStatus.Suspended ? "suspensa" : "indisponível")}. Contacte o suporte."
                );
                return;
            }
            ctx.Set(t, source!);
        }
        try
        {
            await next(http);
        }
        catch (TenantRequiredException) when (!http.Response.HasStarted)
        {
            await Reject(
                http,
                400,
                "TENANT-REQUIRED",
                "Indique a empresa (subdomínio, cabeçalho X-Tenant ou código da empresa)."
            );
        }
    }

    /// <summary>"hortomar.hortogest.ao" com base "hortogest.ao" → "hortomar"; "www" e o domínio base → nulo.</summary>
    public static string? SubdomainOf(string host, string baseDomain)
    {
        host = host.ToLowerInvariant().TrimEnd('.');
        baseDomain = baseDomain.ToLowerInvariant().Trim('.');
        if (!host.EndsWith("." + baseDomain, StringComparison.Ordinal))
            return null;
        var label = host[..^(baseDomain.Length + 1)];
        return label.Length == 0 || label.Contains('.') || label is "www" or "app" or "admin"
            ? null
            : label;
    }

    internal static Task Reject(HttpContext http, int status, string rule, string message)
    {
        http.Response.StatusCode = status;
        return http.Response.WriteAsJsonAsync(
            new
            {
                type = "https://hortogest.ao/problems/tenant",
                title = message,
                status,
                violations = new[] { new { ruleId = rule, message } },
            },
            options: null,
            contentType: "application/problem+json"
        );
    }
}
