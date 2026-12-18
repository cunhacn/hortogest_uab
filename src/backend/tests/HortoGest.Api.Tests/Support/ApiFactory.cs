/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using HortoGest.Infrastructure.Persistence;
using HortoGest.Infrastructure.Persistence.Setup;
using HortoGest.Modules.Fps.Clients;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HortoGest.Api.Tests.Support;

/// <summary>
/// Testes de integração contra um servidor MySQL real: HORTOGEST_TEST_CS (ligação ao servidor, sem base) ou um contentor
/// efémero mysql:8.4 (Testcontainers). Recria o catálogo e as bases das empresas com os conjuntos de dados (referência +
/// demonstração) e arranca a API em memória. A Open-Meteo é substituída por um handler falso.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Db = "hortogest_it";
    public const string CatalogDb = "hortogest_it_catalog";
    public const string Tenant = "hortomar";

    /// <summary>Segunda empresa (base vazia, só dados de referência) para os testes de isolamento.</summary>
    public const string OtherTenant = "pescangola",
        OtherDb = "hortogest_it_pescangola";

    /// <summary>Ligação ao servidor MySQL em teste (sem a base).</summary>
    public static readonly string DbServer = Environment.GetEnvironmentVariable("HORTOGEST_TEST_CS")
        is { Length: > 0 } cs
        ? DatabaseProviders.Server(cs)
        : MySqlContainer.Server;

    public static DatabaseTarget Target(string db) =>
        new(
            DatabaseProviders.ForDatabase(DbServer, db),
            db,
            Environment.GetEnvironmentVariable("HORTOGEST_TEST_SERVER_VERSION")
        );

    public static readonly DatabaseTarget CatalogTarget = Target(CatalogDb);
    public static readonly string Cs = Target(Db).ConnectionString;
    public static readonly string CatalogCs = CatalogTarget.ConnectionString;
    public static readonly string Password = TestPassword.New();
    private readonly Dictionary<string, string> _tokens = [];
    private readonly Dictionary<string, string> _keys = [];
    private readonly SemaphoreSlim _lock = new(1, 1);

    private static string Env(string k, string d) =>
        Environment.GetEnvironmentVariable(k) is { Length: > 0 } v ? v : d;

    public async ValueTask InitializeAsync()
    {
        await DatabaseSetup.CreateCatalogAsync(CatalogTarget, drop: true);
        await DatabaseSetup.CreateTenantDatabaseAsync(Target(Db), demo: true, drop: true);
        await DatabaseSetup.RegisterTenantAsync(
            CatalogTarget,
            Tenant,
            "Hortomar — Pescas e Comércio, Lda.",
            Target(Db)
        );
        await DatabaseSetup.CreateTenantDatabaseAsync(Target(OtherDb), demo: false, drop: true);
        await DatabaseSetup.RegisterTenantAsync(
            CatalogTarget,
            OtherTenant,
            "Pescangola, S.A.",
            Target(OtherDb)
        );
        await DemoSeeder.RunAsync(Services);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Catalog", CatalogCs);
        builder.UseSetting("HortoGest:Catalog:Database", CatalogDb);
        builder.UseSetting("ConnectionStrings:TenantTemplate", DbServer);
        builder.UseSetting("HortoGest:Tenancy:DefaultTenant", Tenant); // os testes existentes usam a empresa por omissão
        builder.UseSetting("HortoGest:Tenancy:BaseDomain", "hortogest.test");
        builder.UseSetting("HortoGest:Tenancy:PublicDirectory", "true");
        builder.UseSetting("HortoGest:SeedDemoUsers", "false");
        builder.UseSetting("HortoGest:DemoPassword", Password);
        builder.UseSetting("HortoGest:Signing:AllowGenerate", "true");
        builder.UseSetting(
            "HortoGest:Signing:KeyDirectory",
            Path.Combine(Path.GetTempPath(), "hortogest-it-keys")
        );
        builder.UseSetting(
            "HortoGest:Storage:Root",
            Path.Combine(Path.GetTempPath(), "hortogest-it-storage")
        );
        builder.ConfigureLogging(l =>
            l.AddProvider(
                new FileLoggerProvider(Path.Combine(AppContext.BaseDirectory, "api-tests.log"))
            )
        );
        builder.ConfigureTestServices(s =>
            s.AddHttpClient(nameof(OpenMeteoClient))
                .ConfigurePrimaryHttpMessageHandler(() => new FakeOpenMeteo())
        );
    }

    public new async ValueTask DisposeAsync() => await base.DisposeAsync();

    /// <summary>Cliente autenticado com 2FA (ativa o 2FA na primeira utilização do utilizador).</summary>
    public async Task<HttpClient> ClientAsync(string user, Guid? deviceId = null)
    {
        var c = CreateClient();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            await TokenAsync(user)
        );
        if (deviceId is { } d)
            c.DefaultRequestHeaders.Add("X-Device-Id", d.ToString());
        return c;
    }

    public async Task<string> TokenAsync(string user)
    {
        await _lock.WaitAsync();
        try
        {
            if (_tokens.TryGetValue(user, out var t))
                return t;
            var c = CreateClient();
            var first = await c.PostAsJsonAsync(
                "/auth/login",
                new { username = user, password = Password }
            );
            if (first.StatusCode == HttpStatusCode.OK)
            {
                var tok = (await first.Content.ReadFromJsonAsync<JsonObject>())![
                    "accessToken"
                ]!.GetValue<string>();
                c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                    "Bearer",
                    tok
                );
                var setup = (await c.GetFromJsonAsync<JsonObject>("/auth/2fa"))!;
                var key = setup["sharedKey"]!.GetValue<string>();
                (
                    await c.PostAsJsonAsync("/auth/2fa/enable", new { code = Totp.Code(key) })
                ).EnsureSuccessStatusCode();
                _keys[user] = key;
            }
            var res = await CreateClient()
                .PostAsJsonAsync(
                    "/auth/login",
                    new
                    {
                        username = user,
                        password = Password,
                        twoFactorCode = Totp.Code(
                            _keys[user],
                            DateTimeOffset.UtcNow.AddSeconds(30)
                        ),
                    }
                );
            res.EnsureSuccessStatusCode();
            return _tokens[user] = (await res.Content.ReadFromJsonAsync<JsonObject>())![
                "accessToken"
            ]!.GetValue<string>();
        }
        finally
        {
            _lock.Release();
        }
    }

    public string KeyOf(string user) => _keys[user];
}
