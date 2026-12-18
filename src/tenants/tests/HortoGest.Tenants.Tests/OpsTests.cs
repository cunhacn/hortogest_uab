/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using HortoGest.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using Xunit;

namespace HortoGest.Tenants.Tests;

[Collection("ops")]
public sealed class OpsTests(OpsFactory ops)
{
    private static async Task<JsonNode> Json(
        HttpResponseMessage r,
        HttpStatusCode expected = HttpStatusCode.OK
    )
    {
        var body = await r.Content.ReadAsStringAsync();
        Assert.True(
            r.StatusCode == expected || (expected == HttpStatusCode.OK && r.IsSuccessStatusCode),
            $"Esperado {(int)expected}, obtido {(int)r.StatusCode}: {body}"
        );
        return body.Length == 0 ? new JsonObject() : JsonNode.Parse(body)!;
    }

    [Fact]
    public async Task Only_platform_operators_with_2FA_can_manage_companies()
    {
        await using (var s = ops.Services.CreateAsyncScope())
        {
            var um = s.ServiceProvider.GetRequiredService<UserManager<AppIdentityUser>>();
            if (await um.FindByNameAsync("cliente") is null)
                await um.CreateAsync(
                    new AppIdentityUser
                    {
                        Id = Guid.CreateVersion7(),
                        UserName = "cliente",
                        Email = "cliente@x.ao",
                    },
                    OpsFactory.Password
                );
        }
        var anon = ops.CreateClient();
        await Json(
            await anon.PostAsJsonAsync(
                "/ops/auth/login",
                new { username = "cliente", password = OpsFactory.Password }
            ),
            HttpStatusCode.Unauthorized
        );
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anon.GetAsync("/ops/api/tenants")).StatusCode
        );

        var c = await ops.OperatorAsync();
        var me = await Json(await c.GetAsync("/ops/auth/me"));
        Assert.Equal("OWNER", me["role"]!.GetValue<string>());
        await Json(await c.GetAsync("/ops/api/tenants"));
    }

    [Fact]
    public async Task Operator_provisions_brands_suspends_and_staffs_a_company_ADR_022()
    {
        var c = await ops.OperatorAsync();
        var code = "ops-" + Guid.NewGuid().ToString("N")[..6];
        var bad = await Json(
            await c.PostAsJsonAsync(
                "/ops/api/tenants",
                new
                {
                    code = "X!",
                    name = "X",
                    adminUsername = "a",
                    adminEmail = "a@a.ao",
                    adminDisplayName = "A",
                    adminPassword = OpsFactory.Password,
                }
            ),
            HttpStatusCode.UnprocessableEntity
        );
        Assert.Equal("CATR-001", bad["violations"]![0]!["ruleId"]!.GetValue<string>());

        var created = await Json(
            await c.PostAsJsonAsync(
                "/ops/api/tenants",
                new
                {
                    code,
                    name = "Pescas do Namibe",
                    nif = (string?)null,
                    subdomain = code,
                    primaryColor = "#0B5394",
                    adminUsername = "admin." + code,
                    adminEmail = $"admin@{code}.ao",
                    adminDisplayName = "Administrador Namibe",
                    adminPassword = OpsFactory.Password,
                }
            ),
            HttpStatusCode.Created
        );
        var id = created["id"]!.GetValue<int>();
        ops.CreatedDbs.Add(created["dbName"]!.GetValue<string>());
        Assert.Equal("ACTIVE", created["status"]!.GetValue<string>());

        // base criada com o esquema e os dados de referência; administrador com o papel ADMIN
        await using (
            var db = new MySqlConnection(
                new MySqlConnectionStringBuilder(OpsFactory.MySqlServer)
                {
                    Database = created["dbName"]!.GetValue<string>(),
                }.ConnectionString
            )
        )
        {
            await db.OpenAsync();
            await using var cmd = new MySqlCommand("SELECT count(*) FROM plt_app_role", db);
            Assert.True((long)(await cmd.ExecuteScalarAsync())! >= 8);
            await using var adm = new MySqlCommand(
                "SELECT count(*) FROM plt_user_role WHERE urs_rol_code = 'ADMIN'",
                db
            );
            Assert.Equal(1L, (long)(await adm.ExecuteScalarAsync())!);
        }
        var detail = await Json(await c.GetAsync($"/ops/api/tenants/{id}"));
        Assert.True(detail["members"]![0]!["isAdmin"]!.GetValue<bool>());
        Assert.NotNull(detail["migrations"]); // as migrações existentes ficam marcadas como aplicadas (v5.0: nenhuma)

        // logótipo
        var png = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="
        );
        using (var form = new MultipartFormDataContent())
        {
            var f = new ByteArrayContent(png);
            f.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            form.Add(f, "file", "logo.png");
            Assert.Equal(
                HttpStatusCode.NoContent,
                (await c.PutAsync($"/ops/api/tenants/{id}/logo", form)).StatusCode
            );
        }
        Assert.Equal(
            png,
            await (await c.GetAsync($"/ops/api/tenants/{id}/logo")).Content.ReadAsByteArrayAsync()
        );
        using (var form = new MultipartFormDataContent())
        {
            form.Add(
                new ByteArrayContent("<svg><script>alert(1)</script></svg>"u8.ToArray()),
                "file",
                "logo.svg"
            );
            var p = await Json(
                await c.PutAsync($"/ops/api/tenants/{id}/logo", form),
                HttpStatusCode.UnprocessableEntity
            );
            Assert.Equal("CATR-006", p["violations"]![0]!["ruleId"]!.GetValue<string>());
        }

        // suspensão exige motivo; reativação
        await Json(
            await c.PostAsJsonAsync($"/ops/api/tenants/{id}/suspend", new { reason = "" }),
            HttpStatusCode.UnprocessableEntity
        );
        Assert.Equal(
            HttpStatusCode.NoContent,
            (
                await c.PostAsJsonAsync(
                    $"/ops/api/tenants/{id}/suspend",
                    new { reason = "Contrato terminado" }
                )
            ).StatusCode
        );
        Assert.Equal(
            "SUSPENDED",
            (await Json(await c.GetAsync($"/ops/api/tenants/{id}")))["status"]!.GetValue<string>()
        );
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await c.PostAsync($"/ops/api/tenants/{id}/resume", null)).StatusCode
        );

        // segundo utilizador; o mesmo nome com outro e-mail é recusado
        var u = await Json(
            await c.PostAsJsonAsync(
                $"/ops/api/tenants/{id}/users",
                new
                {
                    username = "fin." + code,
                    email = $"fin@{code}.ao",
                    displayName = "Financeira",
                    password = OpsFactory.Password,
                    admin = false,
                    roles = new[] { "FINANCE" },
                }
            )
        );
        var uid = u["userId"]!.GetValue<string>();
        var dup = await Json(
            await c.PostAsJsonAsync(
                $"/ops/api/tenants/{id}/users",
                new
                {
                    username = "fin." + code,
                    email = "outro@x.ao",
                    displayName = "X",
                    admin = false,
                    roles = new[] { "FINANCE" },
                }
            ),
            HttpStatusCode.UnprocessableEntity
        );
        Assert.Equal("CATR-002", dup["violations"]![0]!["ruleId"]!.GetValue<string>());
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await c.PostAsync($"/ops/api/tenants/{id}/users/{uid}/suspend", null)).StatusCode
        );
        var members = (await Json(await c.GetAsync($"/ops/api/tenants/{id}")))[
            "members"
        ]!.AsArray();
        Assert.Equal(
            "SUSPENDED",
            members.First(m => m!["userId"]!.GetValue<string>() == uid)![
                "status"
            ]!.GetValue<string>()
        );

        var report = (await Json(await c.PostAsync("/ops/api/migrations/apply", null))).AsArray();
        Assert.All(report, r => Assert.Null(r!["error"]?.GetValue<string>()));
        var events = (await Json(await c.GetAsync($"/ops/api/tenants/{id}")))["events"]!
            .AsArray()
            .Select(e => e!["action"]!.GetValue<string>())
            .ToList();
        Assert.Contains("PROVISIONED", events);
        Assert.Contains("SUSPEND", events);
        Assert.Contains("LOGO", events);
    }

    [Fact]
    public async Task Support_operators_can_only_read()
    {
        var owner = await ops.OperatorAsync();
        await Json(
            await owner.PostAsJsonAsync(
                "/ops/api/operators",
                new
                {
                    username = "suporte",
                    email = "suporte@hortogest.ao",
                    password = OpsFactory.Password,
                    role = "SUPPORT",
                }
            )
        );
        var c = ops.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        await Json(
            await c.PostAsJsonAsync(
                "/ops/auth/login",
                new { username = "suporte", password = OpsFactory.Password }
            ),
            HttpStatusCode.NoContent
        );
        var key = (await c.GetFromJsonAsync<JsonObject>("/ops/auth/2fa"))![
            "sharedKey"
        ]!.GetValue<string>();
        await Json(await c.PostAsJsonAsync("/ops/auth/2fa/enable", new { code = Totp.Code(key) }));
        await Json(await c.GetAsync("/ops/api/tenants"));
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await c.PostAsJsonAsync(
                    "/ops/api/tenants",
                    new
                    {
                        code = "nao-pode",
                        name = "X",
                        adminUsername = "x",
                        adminEmail = "x@x.ao",
                        adminDisplayName = "X",
                    }
                )
            ).StatusCode
        );
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/ops/api/operators")).StatusCode);
    }
}
