/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Serialization;
using HortoGest.Api;
using HortoGest.Modules.Emd;
using HortoGest.Modules.Ems;
using HortoGest.Modules.Fps;
using HortoGest.Modules.Fss;
using HortoGest.Platform;
using HortoGest.Platform.Tenancy;
using Microsoft.AspNetCore.ResponseCompression;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddPlatform(builder.Configuration);
builder.Services.AddFps(builder.Configuration);
builder.Services.AddFss(builder.Configuration);
builder.Services.AddEms();
builder.Services.AddEmd();
builder.Services.AddOpenApi(o =>
    o.AddDocumentTransformer(
        (doc, _, _) =>
        {
            doc.Info.Title = "HortoGest API";
            doc.Info.Description =
                "API do HortoGest: Plataforma (PLT, /api/v1/plt), Planeamento das Pescas (FPS, /api/v1/fps), Vendas (FSS, /api/v1/fss) e Despesas (EMS, /api/v1/ems). Multi-empresa: a empresa é indicada pelo subdomínio ou pelo cabeçalho X-Tenant. Erros em Problem Details (RFC 9457) com o código da regra violada.";
            doc.Info.Version = "v1";
            return Task.CompletedTask;
        }
    )
);
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    o.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
});
builder.Services.AddProblemDetails();

// FPS-RN-002 / FSS-RN-002: respostas comprimidas para redes 3G
builder.Services.AddResponseCompression(o =>
{
    o.EnableForHttps = true;
    o.Providers.Add<BrotliCompressionProvider>();
    o.Providers.Add<GzipCompressionProvider>();
});
builder.Services.AddHealthChecks();
builder.Services.AddCors(o =>
    o.AddDefaultPolicy(p =>
        p.WithOrigins(
                builder.Configuration.GetSection("HortoGest:CorsOrigins").Get<string[]>() ?? []
            )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
    )
);

var app = builder.Build();

app.UseResponseCompression();
app.UseExceptionHandler();
app.UseCors();
app.UseTenantResolution(); // ADR-020: subdomínio → X-Tenant → (sessão) → DefaultTenant
app.UseAuthentication();
app.UseTenantSession(); // sessão/token presos a uma empresa
app.UseAuthorization();

app.MapOpenApi("/openapi/{documentName}.json");
app.MapHealthChecks("/health");
app.MapPlatform();

// API REST por subsistema (ADR-049): /api/v1/fps/…, /api/v1/fss/…, /api/v1/ems/…
app.MapFps();
app.MapFss();
app.MapEms();
app.MapEmd();

// Backoffice web (build de produção do React servido pelo mesmo host — padrão BFF, cookies SameSite=Strict)
app.UseDefaultFiles();
app.UseStaticFiles();

// rotas /api desconhecidas não caem no backoffice
app.MapFallback("/api/{**path}", () =>
        Results.Problem(statusCode: 404, title: "Recurso da API inexistente.")
    )
    .AllowAnonymous();
app.MapFallbackToFile("index.html").AllowAnonymous();

if (args.Contains("--seed-demo"))
{
    var i = Array.IndexOf(args, "--tenant");
    await DemoSeeder.RunAsync(app.Services, i >= 0 && i + 1 < args.Length ? args[i + 1] : null);
    await DemoSeeder.LinkOtherTenantsAsync(app.Services);
    return;
}
if (app.Environment.IsDevelopment() && app.Configuration.GetValue("HortoGest:SeedDemoUsers", false))
{
    if (string.IsNullOrEmpty(app.Configuration["HortoGest:DemoPassword"]))
        app.Logger.LogWarning(
            "Utilizadores de demonstração não criados: defina HortoGest:DemoPassword (user-secrets ou HortoGest__DemoPassword)."
        );
    else
    {
        await DemoSeeder.RunAsync(app.Services);
        await DemoSeeder.LinkOtherTenantsAsync(app.Services);
    }
}

app.Run();

public partial class Program;
