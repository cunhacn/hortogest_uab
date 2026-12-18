/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using HortoGest.Api.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HortoGest.Api.Tests;

/// <summary>Plataforma: autenticação com 2FA (PLT-RF-001), papéis (PLT-RF-002), dispositivos (PLTR-003), parâmetros (PLT-RF-005), auditoria (PLT-RF-008).</summary>
[Collection("api")]
public sealed class PlatformTests(ApiFactory api)
{
    [Fact]
    public async Task Api_requires_two_factor_before_any_business_access_PLT_RF_001()
    {
        var admin = await api.ClientAsync("admin");
        await (
            await admin.PostAsJsonAsync(
                "/api/v1/plt/users",
                new
                {
                    username = "novo.gestor",
                    displayName = "Novo Gestor",
                    email = "novo.gestor@hortomar.ao",
                    password = ApiFactory.Password,
                    roles = new[] { new { role = "FLEET_MANAGER" } },
                }
            )
        ).Json(HttpStatusCode.Created);

        var anon = api.CreateClient();
        var login = await (
            await anon.PostAsJsonAsync(
                "/auth/login",
                new { username = "novo.gestor", password = ApiFactory.Password }
            )
        ).Json();
        var c = api.CreateClient();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            login["accessToken"]!.GetValue<string>()
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await c.GetAsync("/api/v1/fps/vessels")).StatusCode
        );
        var me = await (await c.GetAsync("/auth/me")).Json();
        Assert.False(me["twoFactorEnabled"]!.GetValue<bool>());

        var key = (await (await c.GetAsync("/auth/2fa")).Json())["sharedKey"]!.GetValue<string>();
        await (await c.PostAsJsonAsync("/auth/2fa/enable", new { code = "000000" })).Json(
            HttpStatusCode.UnprocessableEntity
        );
        var codes = await (
            await c.PostAsJsonAsync("/auth/2fa/enable", new { code = Totp.Code(key) })
        ).Json();
        Assert.Equal(10, codes["recoveryCodes"]!.AsArray().Count);

        var p = await (
            await anon.PostAsJsonAsync(
                "/auth/login",
                new { username = "novo.gestor", password = ApiFactory.Password }
            )
        ).Json(HttpStatusCode.Unauthorized);
        Assert.Equal("RequiresTwoFactor", p["detail"]!.GetValue<string>());
        var ok = await (
            await anon.PostAsJsonAsync(
                "/auth/login",
                new
                {
                    username = "novo.gestor",
                    password = ApiFactory.Password,
                    recoveryCode = codes["recoveryCodes"]![0]!.GetValue<string>(),
                }
            )
        ).Json();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            ok["accessToken"]!.GetValue<string>()
        );
        await (await c.GetAsync("/api/v1/fps/vessels")).Json();
        Assert.NotNull(ok["refreshToken"]);
        var refreshed = await (
            await anon.PostAsJsonAsync(
                "/auth/refresh",
                new { refreshToken = ok["refreshToken"]!.GetValue<string>() }
            )
        ).Json();
        Assert.NotNull(refreshed["accessToken"]);
    }

    [Fact]
    public async Task Account_locks_after_five_failed_attempts_PLT_RF_001()
    {
        var anon = api.CreateClient();
        for (var i = 0; i < 5; i++)
            await (
                await anon.PostAsJsonAsync(
                    "/auth/login",
                    new { username = "financeiro", password = "errada-" + i }
                )
            ).Json(HttpStatusCode.Unauthorized);
        var p = await (
            await anon.PostAsJsonAsync(
                "/auth/login",
                new { username = "financeiro", password = ApiFactory.Password }
            )
        ).Json(HttpStatusCode.Unauthorized);
        Assert.Equal("LockedOut", p["detail"]!.GetValue<string>());
    }

    [Fact]
    public async Task Administration_is_restricted_to_admin_role_PLT_RF_002()
    {
        var gestor = await api.ClientAsync("gestor");
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await gestor.GetAsync("/api/v1/plt/users")).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await gestor.PutAsJsonAsync(
                    "/api/v1/plt/parameters/FPS_MIN_CREW",
                    new { value = "2" }
                )
            ).StatusCode
        );
        var users = (
            await (await (await api.ClientAsync("admin")).GetAsync("/api/v1/plt/users")).Json()
        ).AsArray();
        var mestre = users.Single(u => u!["username"]!.GetValue<string>() == "mestre")!;
        Assert.Contains(mestre["roles"]!.AsArray(), r =>
            r!["role"]!.GetValue<string>() == "MASTER" && r["vesselId"]!.GetValue<int>() == 1
        );
    }

    [Fact]
    public async Task Parameters_validate_type_and_concurrency_and_are_audited_PLT_RF_005()
    {
        var admin = await api.ClientAsync("admin");
        var par = (await (await admin.GetAsync("/api/v1/plt/parameters")).Json())
            .AsArray()
            .Single(p => p!["code"]!.GetValue<string>() == "FPS_BOX_NOMINAL_KG")!;
        var bad = await (
            await admin.PutAsJsonAsync(
                "/api/v1/plt/parameters/FPS_BOX_NOMINAL_KG",
                new { value = "vinte" }
            )
        ).Json(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("PLT-RF-005", bad.RuleIds());

        var stale = new HttpRequestMessage(
            HttpMethod.Put,
            "/api/v1/plt/parameters/FPS_BOX_NOMINAL_KG"
        )
        {
            Content = JsonContent.Create(new { value = "26" }),
        };
        stale.Headers.TryAddWithoutValidation("If-Match", "\"999\"");
        await (await admin.SendAsync(stale)).Json(HttpStatusCode.Conflict);

        var put = new HttpRequestMessage(
            HttpMethod.Put,
            "/api/v1/plt/parameters/FPS_BOX_NOMINAL_KG"
        )
        {
            Content = JsonContent.Create(new { value = "25.0" }),
        };
        put.Headers.TryAddWithoutValidation("If-Match", $"\"{par["rowVersion"]}\"");
        var updated = await (await admin.SendAsync(put)).Json();
        Assert.Equal(
            par["rowVersion"]!.GetValue<int>() + 1,
            updated["rowVersion"]!.GetValue<int>()
        );

        var audit = await (
            await admin.GetAsync("/api/v1/plt/audit?entity=SYSTEM_PARAMETER")
        ).Json();
        Assert.Contains(audit["items"]!.AsArray(), a =>
            a!["key"]?.GetValue<string>() == "FPS_BOX_NOMINAL_KG"
            && a["user"]?.GetValue<string>() == "admin"
        );
    }

    [Fact]
    public async Task Devices_must_be_approved_and_scoped_before_sync_PLTR_003()
    {
        var mestre = await api.ClientAsync("mestre");
        var id = Guid.CreateVersion7();
        var reg = await (
            await mestre.PostAsJsonAsync(
                "/api/v1/plt/devices/register",
                new
                {
                    deviceId = id,
                    name = "Tablet teste",
                    deviceType = "TABLET",
                    model = "Tab",
                    appVersion = "1.0.0",
                }
            )
        ).Json();
        Assert.Equal("PENDING", reg["status"]!.GetValue<string>());

        var dev = await api.ClientAsync("mestre", id);
        var p = await (await dev.GetAsync("/api/v1/sync/pull")).Json(HttpStatusCode.Forbidden);
        Assert.Contains("PLTR-003", p.RuleIds());

        var admin = await api.ClientAsync("admin");
        await (
            await admin.PutAsJsonAsync(
                $"/api/v1/plt/devices/{id}",
                new { name = "Tablet teste", assignedVesselId = 1 }
            )
        ).Json();
        await (await admin.PostAsync($"/api/v1/plt/devices/{id}/approve", null)).Json();
        var pull = await (await dev.GetAsync("/api/v1/sync/pull")).Json();
        Assert.NotEmpty(pull["changes"]!.AsArray());

        await (await admin.PostAsync($"/api/v1/plt/devices/{id}/block", null)).Json();
        await (await dev.GetAsync("/api/v1/sync/pull")).Json(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Outbox_dispatcher_publishes_pending_cloud_events_ADR_005()
    {
        var dispatcher = api.Services.GetRequiredService<HortoGest.Platform.OutboxDispatcher>();
        await using var scope = api.Services.CreateAsyncScope();
        var db =
            scope.ServiceProvider.GetRequiredService<HortoGest.Infrastructure.Data.HortoGestDbContext>();
        HortoGest.Infrastructure.Outbox.Publish(db, "PLT", "plt.test.v1", new { hello = "mundo" });
        await db.SaveChangesAsync();
        while (await dispatcher.DispatchAsync(50) > 0) { }
        Assert.False(await db.OutboxMessage.AnyAsync(o => o.ObxProcessedAt == null));
        var msg = await db
            .OutboxMessage.AsNoTracking()
            .FirstAsync(o => o.ObxEventType == "plt.test.v1");
        var env = JsonNode.Parse(msg.ObxPayload)!;
        Assert.Equal("1.0", env["specversion"]!.GetValue<string>());
        Assert.Equal("/hortogest/plt", env["source"]!.GetValue<string>());
    }
}
