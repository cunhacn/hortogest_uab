/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using MySqlConnector;
using Xunit;

namespace HortoGest.Tenants.Tests;

/// <summary>Catálogo de testes recriado com db/create_catalog.sh e operador OWNER "operador" (semente de desenvolvimento).</summary>
public sealed class OpsFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Catalog = "hortogest_ops_catalog";
    public const string OperatorUser = "operador";
    public static readonly string Password = TestPassword.New();

    public static string Env(string k, string d) =>
        Environment.GetEnvironmentVariable(k) is { Length: > 0 } v ? v : d;

    /// <summary>Servidor MySQL dos testes (variável HORTOGEST_TEST_CS, ver .env.example).</summary>
    public static readonly string MySqlServer = new MySqlConnectionStringBuilder(
        Env("HORTOGEST_TEST_CS", "") is { Length: > 0 } cs
            ? cs
            : throw new InvalidOperationException(
                "Defina HORTOGEST_TEST_CS com a ligação ao servidor MySQL dos testes (ver .env.example)."
            )
    )
    {
        Database = "",
    }.ConnectionString;
    public readonly List<string> CreatedDbs = [];
    public string? OperatorKey;

    public async ValueTask InitializeAsync()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (
            root is not null && !File.Exists(Path.Combine(root.FullName, "db", "create_catalog.sh"))
        )
            root = root.Parent;
        var psi = new ProcessStartInfo(
            "bash",
            Path.Combine(root!.FullName, "db", "create_catalog.sh")
        )
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };
        psi.Environment["CATALOG"] = Catalog;
        psi.Environment["SERVER_CS"] = MySqlServer;
        using var p = Process.Start(psi)!;
        var err = await p.StandardError.ReadToEndAsync();
        await p.StandardOutput.ReadToEndAsync();
        await p.WaitForExitAsync();
        if (p.ExitCode != 0)
            throw new InvalidOperationException(err);
        _ = Services; // arranca a aplicação (semeia o operador)
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting(
            "ConnectionStrings:Catalog",
            new MySqlConnectionStringBuilder(MySqlServer) { Database = Catalog }.ConnectionString
        );
        builder.UseSetting("ConnectionStrings:TenantTemplate", MySqlServer);
        builder.UseSetting("HortoGest:Ops:SeedDemoOperator", "true");
        builder.UseSetting("HortoGest:Ops:DemoUsername", OperatorUser);
        builder.UseSetting("HortoGest:Ops:DemoPassword", Password);
    }

    public new async ValueTask DisposeAsync()
    {
        await using var c = new MySqlConnection(MySqlServer);
        await c.OpenAsync();
        foreach (var db in CreatedDbs)
            await using (var cmd = new MySqlCommand($"DROP DATABASE IF EXISTS `{db}`", c))
                await cmd.ExecuteNonQueryAsync();
        await base.DisposeAsync();
    }

    /// <summary>Cliente com cookie de operador autenticado com 2FA (ativa o 2FA na primeira vez).</summary>
    public async Task<HttpClient> OperatorAsync()
    {
        var c = CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        if (OperatorKey is null)
        {
            (
                await c.PostAsJsonAsync(
                    "/ops/auth/login",
                    new { username = OperatorUser, password = Password }
                )
            ).EnsureSuccessStatusCode();
            OperatorKey = (await c.GetFromJsonAsync<JsonObject>("/ops/auth/2fa"))![
                "sharedKey"
            ]!.GetValue<string>();
            (
                await c.PostAsJsonAsync(
                    "/ops/auth/2fa/enable",
                    new { code = Totp.Code(OperatorKey) }
                )
            ).EnsureSuccessStatusCode();
            return c;
        }
        (
            await c.PostAsJsonAsync(
                "/ops/auth/login",
                new
                {
                    username = OperatorUser,
                    password = Password,
                    twoFactorCode = Totp.Code(OperatorKey),
                }
            )
        ).EnsureSuccessStatusCode();
        return c;
    }
}
