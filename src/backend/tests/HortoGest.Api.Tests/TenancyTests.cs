/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using HortoGest.Api.Tests.Support;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Tenancy;
using HortoGest.Infrastructure.Tenancy.Catalog;
using HortoGest.Infrastructure.Tenancy.Provisioning;
using HortoGest.Platform.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HortoGest.Api.Tests;

/// <summary>
/// Multi-empresa (ADR-019/020/021): resolução por subdomínio e X-Tenant, sessão presa à empresa, associação obrigatória,
/// isolamento dos dados entre bases, troca de empresa, suspensão, logótipo e aprovisionamento.
/// </summary>
[Collection("api")]
public sealed class TenancyTests(ApiFactory api)
{
    private HttpClient For(string tenant, string? token = null)
    {
        var c = api.CreateClient();
        c.DefaultRequestHeaders.Add("X-Tenant", tenant);
        if (token is not null)
            c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private async Task<TenantInfo> Other()
    {
        var store = api.Services.GetRequiredService<TenantStore>();
        store.Invalidate();
        return (await store.FindAsync(ApiFactory.OtherTenant))!;
    }

    /// <summary>Associa o utilizador (já existente e com 2FA) à segunda empresa, como faria a Gestão de Empresas.</summary>
    private async Task JoinOther(string user, params string[] roles)
    {
        await api.TokenAsync(user); // garante o utilizador com 2FA ativo
        await using var s = api.Services.CreateAsyncScope();
        var p = s.ServiceProvider.GetRequiredService<MembershipService>();
        await p.AddUserAsync(
            await Other(),
            new NewTenantUser(user, $"{user}@hortomar.ao", $"{user} (Pescangola)", null, roles),
            tenantAdmin: roles.Contains("ADMIN"),
            by: null
        );
    }

    private async Task<string> LoginAsync(HttpClient c, string user)
    {
        var r = await (
            await c.PostAsJsonAsync(
                "/auth/login",
                new
                {
                    username = user,
                    password = ApiFactory.Password,
                    twoFactorCode = Totp.Code(api.KeyOf(user)),
                }
            )
        ).Json();
        return r["accessToken"]!.GetValue<string>();
    }

    [Fact]
    public async Task Unknown_company_is_rejected_and_public_info_needs_no_login_PLT_RF_013()
    {
        var p = await (
            await For("nao-existe")
                .PostAsJsonAsync(
                    "/auth/login",
                    new { username = "admin", password = ApiFactory.Password }
                )
        ).Json(HttpStatusCode.NotFound);
        Assert.Contains("TENANT-NOT-FOUND", p.RuleIds());

        var info = await (
            await api.CreateClient().GetAsync($"/tenant/{ApiFactory.OtherTenant}")
        ).Json();
        Assert.Equal("Pescangola, S.A.", info["name"]!.GetValue<string>());
        Assert.Equal("/logo.svg", info["logoUrl"]!.GetValue<string>()); // sem logótipo próprio → logótipo do produto
        var dir = (await (await api.CreateClient().GetAsync("/tenant/directory")).Json()).AsArray();
        Assert.Contains(dir, t => t!["code"]!.GetValue<string>() == ApiFactory.OtherTenant);
    }

    [Fact]
    public async Task Subdomain_selects_the_company_ADR_021()
    {
        Assert.Equal(
            "hortomar",
            TenantResolutionMiddleware.SubdomainOf("hortomar.hortogest.ao", "hortogest.ao")
        );
        Assert.Null(TenantResolutionMiddleware.SubdomainOf("hortogest.ao", "hortogest.ao"));
        Assert.Null(TenantResolutionMiddleware.SubdomainOf("www.hortogest.ao", "hortogest.ao"));
        Assert.Null(TenantResolutionMiddleware.SubdomainOf("a.b.hortogest.ao", "hortogest.ao"));

        await using (var s = api.Services.CreateAsyncScope())
        {
            var p = s.ServiceProvider.GetRequiredService<TenantProvisioner>();
            var t = await Other();
            await p.UpdateAsync(t.Id, t.Name, null, null, "pescangola", null);
            await s
                .ServiceProvider.GetRequiredService<TenantBrandingService>()
                .SetColorAsync(t.Id, "#0B5394", null);
        }
        var c = api.CreateClient();
        var req = new HttpRequestMessage(HttpMethod.Get, "/tenant/current");
        req.Headers.Host = "pescangola.hortogest.test";
        var cur = await (await c.SendAsync(req)).Json();
        Assert.Equal(ApiFactory.OtherTenant, cur["tenant"]!["code"]!.GetValue<string>());
        Assert.Equal("SUBDOMAIN", cur["source"]!.GetValue<string>());
        Assert.Equal("#0B5394", cur["tenant"]!["primaryColor"]!.GetValue<string>());
    }

    [Fact]
    public async Task Only_members_can_log_in_and_the_session_is_bound_to_its_company_PLT_RF_013()
    {
        await api.TokenAsync("vendedora");
        // a vendedora não pertence à Pescangola: mesmas credenciais, login recusado como se fossem inválidas
        var denied = await (
            await For(ApiFactory.OtherTenant)
                .PostAsJsonAsync(
                    "/auth/login",
                    new
                    {
                        username = "vendedora",
                        password = ApiFactory.Password,
                        twoFactorCode = Totp.Code(api.KeyOf("vendedora")),
                    }
                )
        ).Json(HttpStatusCode.Unauthorized);
        Assert.Equal("Failed", denied["detail"]!.GetValue<string>());

        // um token da Hortomar não serve para pedir dados da Pescangola
        var token = await api.TokenAsync("gestor");
        var p = await (
            await For(ApiFactory.OtherTenant, token).GetAsync("/api/v1/fps/vessels")
        ).Json(HttpStatusCode.Forbidden);
        Assert.Contains("TENANT-MISMATCH", p.RuleIds());
        // sem cabeçalho, vale a empresa da sessão
        var c = api.CreateClient();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        Assert.NotEmpty((await (await c.GetAsync("/api/v1/fps/vessels")).Json()).AsArray());
        var me = await (await c.GetAsync("/auth/me")).Json();
        Assert.Equal(ApiFactory.Tenant, me["tenant"]!["code"]!.GetValue<string>());
    }

    [Fact]
    public async Task Each_company_sees_only_its_own_data_and_a_user_can_switch_companies_ADR_020()
    {
        await JoinOther("direcao", "MANAGEMENT");
        var other = For(ApiFactory.OtherTenant);
        var token = await LoginAsync(other, "direcao");
        var c = For(ApiFactory.OtherTenant, token);
        Assert.Empty((await (await c.GetAsync("/api/v1/fps/vessels")).Json()).AsArray()); // base da Pescangola: sem embarcações
        var me = await (await c.GetAsync("/auth/me")).Json();
        Assert.Equal(ApiFactory.OtherTenant, me["tenant"]!["code"]!.GetValue<string>());
        Assert.Contains("MANAGEMENT", me["roles"]!.AsArray().Select(r => r!.GetValue<string>()));
        Assert.Equal("direcao (Pescangola)", me["displayName"]!.GetValue<string>()); // perfil local de cada empresa

        var tenants = (await (await c.GetAsync("/auth/tenants")).Json()).AsArray();
        Assert.Equal(2, tenants.Count);

        // troca para a Hortomar sem nova palavra-passe: novo token preso à outra empresa
        var hortomarToken = (
            await (
                await c.PostAsJsonAsync("/auth/switch", new { tenant = ApiFactory.Tenant })
            ).Json()
        )["accessToken"]!.GetValue<string>();
        var h = For(ApiFactory.Tenant, hortomarToken);
        Assert.NotEmpty((await (await h.GetAsync("/api/v1/fps/vessels")).Json()).AsArray());

        // as tarefas do Worker correm em cada empresa, cada uma na sua base
        await using (var s = api.Services.CreateAsyncScope())
        {
            var runner = s.ServiceProvider.GetRequiredService<TenantRunner>();
            var counts = await runner.ForEachAsync(
                async (sp, t, ct) =>
                    await sp.GetRequiredService<HortoGestDbContext>().Vessel.CountAsync(ct)
            );
            Assert.True(counts[ApiFactory.Tenant] > 0);
            Assert.Equal(0, counts[ApiFactory.OtherTenant]);
        }

        // não pode trocar para uma empresa a que não pertence
        var vend = For(ApiFactory.Tenant, await api.TokenAsync("vendedora"));
        var no = await (
            await vend.PostAsJsonAsync("/auth/switch", new { tenant = ApiFactory.OtherTenant })
        ).Json(HttpStatusCode.Forbidden);
        Assert.Contains("PLT-RF-013", no.RuleIds());
    }

    [Fact]
    public async Task Suspended_company_is_blocked_and_reactivated_CATR_005()
    {
        var t = await Other();
        await using (var s0 = api.Services.CreateAsyncScope()) // utilizador só da Pescangola (sem 2FA: basta para o teste do estado)
            await s0
                .ServiceProvider.GetRequiredService<MembershipService>()
                .AddUserAsync(
                    t,
                    new NewTenantUser(
                        "caixa.pescangola",
                        "caixa@pescangola.ao",
                        "Caixa",
                        ApiFactory.Password,
                        ["SALES_OPERATOR"]
                    ),
                    false,
                    null
                );
        var token = (
            await (
                await For(ApiFactory.OtherTenant)
                    .PostAsJsonAsync(
                        "/auth/login",
                        new { username = "caixa.pescangola", password = ApiFactory.Password }
                    )
            ).Json()
        )["accessToken"]!.GetValue<string>();
        await using (var s = api.Services.CreateAsyncScope())
            await s
                .ServiceProvider.GetRequiredService<TenantSuspensionService>()
                .SetStatusAsync(t.Id, false, "Falta de pagamento", null);
        var p = await (
            await For(ApiFactory.OtherTenant, token).GetAsync("/api/v1/fps/vessels")
        ).Json(HttpStatusCode.Forbidden);
        Assert.Contains("TENANT-SUSPENDED", p.RuleIds());
        var info = await (
            await api.CreateClient().GetAsync($"/tenant/{ApiFactory.OtherTenant}")
        ).Json(); // o ecrã de entrada mostra o estado
        Assert.Equal("SUSPENDED", info["status"]!.GetValue<string>());

        await using (var s = api.Services.CreateAsyncScope())
            await s
                .ServiceProvider.GetRequiredService<TenantSuspensionService>()
                .SetStatusAsync(t.Id, true, null, null);
        var me = await (await For(ApiFactory.OtherTenant, token).GetAsync("/auth/me")).Json();
        Assert.Equal(ApiFactory.OtherTenant, me["tenant"]!["code"]!.GetValue<string>());
    }

    [Fact]
    public async Task Company_logo_is_validated_and_served_with_cache_PLT_RF_014()
    {
        var t = await Other();
        await using var s = api.Services.CreateAsyncScope();
        var p = s.ServiceProvider.GetRequiredService<TenantBrandingService>();
        var bad = await Assert.ThrowsAsync<ProvisioningException>(() =>
            p.SetLogoAsync(t.Id, "<svg onload=\"alert(1)\"></svg>"u8.ToArray(), null)
        );
        Assert.Equal("CATR-006", bad.Rule);
        await Assert.ThrowsAsync<ProvisioningException>(() =>
            p.SetLogoAsync(t.Id, "GIF89a"u8.ToArray(), null)
        );
        var svg =
            "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 10 10\"><circle cx=\"5\" cy=\"5\" r=\"4\" fill=\"#0B5394\"/></svg>"u8.ToArray();
        await p.SetLogoAsync(t.Id, svg, null);
        var info = await (
            await api.CreateClient().GetAsync($"/tenant/{ApiFactory.OtherTenant}")
        ).Json();
        var url = info["logoUrl"]!.GetValue<string>();
        Assert.StartsWith($"/tenant/{ApiFactory.OtherTenant}/logo?v=", url);
        var res = await api.CreateClient().GetAsync(url);
        Assert.Equal("image/svg+xml", res.Content.Headers.ContentType!.MediaType);
        Assert.Equal(svg, await res.Content.ReadAsByteArrayAsync());
        var again = new HttpRequestMessage(HttpMethod.Get, url);
        again.Headers.TryAddWithoutValidation("If-None-Match", res.Headers.ETag!.Tag);
        Assert.Equal(
            HttpStatusCode.NotModified,
            (await api.CreateClient().SendAsync(again)).StatusCode
        );
    }

    [Fact]
    public async Task New_company_is_provisioned_with_reference_data_and_its_first_admin_ADR_022()
    {
        await using var s = api.Services.CreateAsyncScope();
        var p = s.ServiceProvider.GetRequiredService<TenantProvisioner>();
        var code = "teste-" + Guid.NewGuid().ToString("N")[..6];
        var bad = await Assert.ThrowsAsync<ProvisioningException>(() =>
            p.CreateAsync(new NewTenant("1x", "X"), null)
        );
        Assert.Equal("CATR-001", bad.Rule);
        var t = await p.CreateAsync(
            new NewTenant(
                code,
                "Empresa de Teste",
                Nif: null,
                Admin: new NewTenantUser(
                    "admin." + code,
                    $"admin.{code}@teste.ao",
                    "Administrador Teste",
                    ApiFactory.Password
                )
            ),
            null
        );
        Assert.Equal(TenantStatus.Active, t.Status);
        try
        {
            await using (var ts = api.Services.GetRequiredService<TenantRunner>().Scope(t))
            {
                var db = ts.ServiceProvider.GetRequiredService<HortoGestDbContext>();
                Assert.True(await db.AppRole.CountAsync() >= 8); // dados de referência copiados
                Assert.Equal(0, await db.Vessel.CountAsync());
                var admin = await db.AppUser.Include(u => u.UserRole).SingleAsync();
                Assert.Contains(admin.UserRole, r => r.UrsRolCode == "ADMIN");
            }
            // o novo administrador entra na sua empresa (e é conduzido à ativação do 2FA)
            var login = await (
                await For(code)
                    .PostAsJsonAsync(
                        "/auth/login",
                        new { username = "admin." + code, password = ApiFactory.Password }
                    )
            ).Json();
            Assert.False(string.IsNullOrEmpty(login["accessToken"]?.GetValue<string>()));
            var report = await s
                .ServiceProvider.GetRequiredService<TenantMigrationService>()
                .MigrateAllAsync(null);
            Assert.All(report, r =>
                Assert.Null(
                    JsonNode
                        .Parse(System.Text.Json.JsonSerializer.Serialize(r))!["error"]
                        ?.GetValue<string>()
                )
            );
        }
        finally
        {
            await p.ArchiveAsync(t.Id, null);
            api.Services.GetRequiredService<TenantStore>().Invalidate();
        }
    }
}
