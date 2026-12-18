/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace HortoGest.Platform.Http;

public static class EndpointExtensions
{
    /// <summary>Grupo /api/v1/... com tradução de erros e autenticação + 2FA obrigatórios (PLTR-001).</summary>
    public static RouteGroupBuilder MapApiGroup(
        this IEndpointRouteBuilder app,
        string prefix,
        string tag
    ) =>
        app.MapGroup("/api/v1" + prefix)
            .WithTags(tag)
            .AddEndpointFilter<ErrorTranslationFilter>()
            .RequireAuthorization(Security.Policies.Mfa);

    /// <summary>Lê o cabeçalho If-Match (ETag = ROW_VERSION) para concorrência otimista.</summary>
    public static int? IfMatch(this HttpRequest req) =>
        int.TryParse(req.Headers.IfMatch.ToString().Trim('"', 'W', '/'), out var v) ? v : null;
}
