/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Serialization;
using HortoGest.Infrastructure.Identity;
using HortoGest.Infrastructure.Tenancy;
using HortoGest.Tenants.Api;
using Microsoft.AspNetCore.Identity;

// Gestão de Empresas (ADR-021): aplicação separada da API de negócio, com API e interface próprias, implantada à parte
// (ex.: admin.hortogest.ao). Partilha apenas o catálogo (empresas, utilizadores globais, associações) e os scripts da
// base de dados das empresas. Acesso só para operadores da plataforma (cat.PLATFORM_OPERATOR) com 2FA.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddTenantCatalog(builder.Configuration);
builder
    .Services.AddIdentityCore<AppIdentityUser>(o =>
    {
        o.Password.RequiredLength = 10;
        o.Password.RequireNonAlphanumeric = false;
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        o.User.RequireUniqueEmail = true;
    })
    .AddSignInManager()
    .AddDefaultTokenProviders()
    .AddEntityFrameworkStores<AppIdentityDbContext>();
builder
    .Services.AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddCookie(IdentityConstants.ApplicationScheme, o =>
    {
        o.Cookie.Name = "hortogest.ops";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        o.ExpireTimeSpan = TimeSpan.FromHours(4);
        o.SlidingExpiration = true;
        o.Events.OnRedirectToLogin = c =>
        {
            c.Response.StatusCode = 401;
            return Task.CompletedTask;
        };
        o.Events.OnRedirectToAccessDenied = c =>
        {
            c.Response.StatusCode = 403;
            return Task.CompletedTask;
        };
    })
    .AddCookie(IdentityConstants.TwoFactorUserIdScheme, o =>
    {
        o.Cookie.Name = "hortogest.ops.2fa";
        o.ExpireTimeSpan = TimeSpan.FromMinutes(5);
    });
builder.Services.AddScoped<
    Microsoft.AspNetCore.Authentication.IClaimsTransformation,
    OperatorClaims
>();
builder.Services.AddAuthorization(Ops.Policies);
builder.Services.AddOpenApi(o =>
    o.AddDocumentTransformer(
        (doc, _, _) =>
        {
            doc.Info.Title = "HortoGest — Gestão de Empresas";
            doc.Info.Description =
                "Aprovisionamento e administração das empresas (tenants) do HortoGest: base de dados por empresa, logótipo, estado e administradores.";
            doc.Info.Version = "v1";
            return Task.CompletedTask;
        }
    )
);
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter())
);
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

var app = builder.Build();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapOpenApi("/openapi/{documentName}.json");
app.MapHealthChecks("/health");
app.MapOps();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapFallbackToFile("index.html").AllowAnonymous();

// Primeiro operador: dotnet run -- --create-operator <utilizador> <email> <palavra-passe>
var ix = Array.IndexOf(args, "--create-operator");
if (ix >= 0)
{
    if (args.Length < ix + 4)
    {
        Console.Error.WriteLine("Uso: --create-operator <utilizador> <email> <palavra-passe>");
        return 2;
    }
    Console.WriteLine(
        await Ops.CreateOperatorAsync(
            app.Services,
            args[ix + 1],
            args[ix + 2],
            args[ix + 3],
            "OWNER"
        )
    );
    return 0;
}
if (
    app.Environment.IsDevelopment()
    && app.Configuration.GetValue("HortoGest:Ops:SeedDemoOperator", false)
)
{
    // operador de demonstração: utilizador e palavra-passe vêm da configuração (user-secrets / variáveis de ambiente), nunca do código
    var demoUser = app.Configuration["HortoGest:Ops:DemoUsername"];
    var demoPassword = app.Configuration["HortoGest:Ops:DemoPassword"];
    if (string.IsNullOrEmpty(demoUser) || string.IsNullOrEmpty(demoPassword))
        app.Logger.LogWarning(
            "Operador de demonstração não criado: defina HortoGest:Ops:DemoUsername e HortoGest:Ops:DemoPassword."
        );
    else
        await Ops.CreateOperatorAsync(
            app.Services,
            demoUser,
            $"{demoUser}@hortogest.ao",
            demoPassword,
            "OWNER"
        );
}

app.Run();
return 0;

public partial class Program;
