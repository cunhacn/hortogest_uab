/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Net;
using System.Net.Http.Json;
using HortoGest.Api.Tests.Support;
using HortoGest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HortoGest.Api.Tests;

/// <summary>FPS pela API web: embarcações, sócios, planeamento, escala, início/fim da pesca, FPL-005, previsões.</summary>
[Collection("api")]
public sealed class FpsTests(ApiFactory api)
{
    private static readonly DateTime Today = DateTime.UtcNow.Date;

    // tripulação-tipo da Hortomar I: (empregado, categoria)
    internal static readonly (int Emp, int Cat)[] Crew =
    [
        (13, 1),
        (2, 3),
        (4, 5),
        (5, 4),
        (6, 4),
        (7, 4),
        (8, 4),
        (9, 4),
        (10, 4),
        (12, 6),
    ];

    private static object CrewBody(IEnumerable<(int Emp, int Cat)> crew) =>
        new { crew = crew.Select(c => new { employeeId = c.Emp, jobCategoryId = c.Cat }) };

    private static object Plan(int vessel, DateTime dep, int hours = 12, int master = 13) =>
        new
        {
            vesselId = vessel,
            plannedDepartureAt = dep,
            plannedReturnAt = dep.AddHours(hours),
            departurePortId = 1,
            areaId = 2,
            targetFishId = 1,
            masterEmployeeId = master,
        };

    [Fact]
    public async Task Vessel_detail_has_etag_and_stale_update_is_rejected_with_409()
    {
        var c = await api.ClientAsync("gestor");
        var res = await c.GetAsync("/api/v1/fps/vessels/1");
        var detail = await res.Json();
        Assert.NotNull(res.Headers.ETag);

        var stale = new HttpRequestMessage(HttpMethod.Put, "/api/v1/fps/vessels/1")
        {
            Content = JsonContent.Create(detail),
        };
        stale.Headers.TryAddWithoutValidation("If-Match", "\"0\"");
        await (await c.SendAsync(stale)).Json(HttpStatusCode.Conflict);

        var ok = new HttpRequestMessage(HttpMethod.Put, "/api/v1/fps/vessels/1")
        {
            Content = JsonContent.Create(detail),
        };
        ok.Headers.IfMatch.Add(res.Headers.ETag!);
        await (await c.SendAsync(ok)).Json();
    }

    [Fact]
    public async Task Partner_shares_must_total_100_and_only_management_can_change_them_FPL_009()
    {
        var shares = new[]
        {
            new
            {
                partnerId = 1,
                sharePercent = 60m,
                startDate = "2024-01-01",
            },
            new
            {
                partnerId = 2,
                sharePercent = 30m,
                startDate = "2024-01-01",
            },
        };
        var gestor = await api.ClientAsync("gestor");
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await gestor.PutAsJsonAsync("/api/v1/fps/vessels/2/partners", shares)).StatusCode
        );

        var direcao = await api.ClientAsync("direcao");
        var p = await (await direcao.PutAsJsonAsync("/api/v1/fps/vessels/2/partners", shares)).Json(
            HttpStatusCode.UnprocessableEntity
        );
        Assert.Contains("FPL-009", p.RuleIds());

        var fixedShares = new[]
        {
            new
            {
                partnerId = 1,
                sharePercent = 70m,
                startDate = "2024-01-01",
            },
            new
            {
                partnerId = 2,
                sharePercent = 30m,
                startDate = "2024-01-01",
            },
        };
        await (await direcao.PutAsJsonAsync("/api/v1/fps/vessels/2/partners", fixedShares)).Json(
            HttpStatusCode.NoContent
        );
        var after = await (await direcao.GetAsync("/api/v1/fps/vessels/2/partners")).Json();
        Assert.Equal(
            100m,
            after["active"]!.AsArray().Sum(s => s!["sharePercent"]!.GetValue<decimal>())
        );
    }

    [Fact]
    public async Task Vessel_in_maintenance_is_not_eligible_FPL_002()
    {
        var c = await api.ClientAsync("gestor");
        var dep = Today.AddDays(9).AddHours(5);
        var e = await (
            await c.GetAsync(
                $"/api/v1/fps/fishing/eligibility?vesselId=2&departure={dep:O}&return={dep.AddHours(12):O}"
            )
        ).Json();
        Assert.False(e["eligible"]!.GetValue<bool>());
        var p = await (await c.PostAsJsonAsync("/api/v1/fps/fishing", Plan(2, dep))).Json(
            HttpStatusCode.UnprocessableEntity
        );
        Assert.Contains("FPL-002", p.RuleIds());
    }

    [Fact]
    public async Task Crew_rules_absence_and_seafarer_book_FPL_012_FPL_021_FPL_003()
    {
        var c = await api.ClientAsync("gestor");
        var created = await (
            await c.PostAsJsonAsync("/api/v1/fps/fishing", Plan(1, Today.AddDays(12).AddHours(5)))
        ).Json(HttpStatusCode.Created);
        var uid = created["uid"]!.GetValue<string>();
        Assert.StartsWith("P-", created["code"]!.GetValue<string>());

        // Luís Manuel (11) está de férias até hoje+14; Domingos Neto (3) tem a cédula a caducar em hoje+11
        var p = await (
            await c.PutAsJsonAsync(
                $"/api/v1/fps/fishing/{uid}/crew",
                CrewBody(Crew.Append((11, 4)).Append((3, 2)))
            )
        ).Json(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("FPL-012", p.RuleIds());
        Assert.Contains("FPL-021", p.RuleIds());

        // o mesmo empregado na pesca planeada de hoje+2 e numa pesca sobreposta → FPL-003
        var overlap = await (
            await c.PostAsJsonAsync(
                "/api/v1/fps/fishing",
                Plan(1, Today.AddDays(12).AddHours(20), 4)
            )
        ).Json(HttpStatusCode.Created);
        await (await c.PutAsJsonAsync($"/api/v1/fps/fishing/{uid}/crew", CrewBody(Crew))).Json(
            HttpStatusCode.NoContent
        );
        var p2 = await (
            await c.PutAsJsonAsync(
                $"/api/v1/fps/fishing/{overlap["uid"]}/crew",
                CrewBody(Crew.Take(1))
            )
        ).Json(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("FPL-003", p2.RuleIds());

        await (
            await c.PostAsJsonAsync(
                $"/api/v1/fps/fishing/{overlap["uid"]}/cancel",
                new { reasonCode = "OTHER", reasonText = "teste" }
            )
        ).Json();
        await (
            await c.PostAsJsonAsync(
                $"/api/v1/fps/fishing/{uid}/cancel",
                new { reasonCode = "OTHER", reasonText = "teste" }
            )
        ).Json();
    }

    [Fact]
    public async Task Full_fishing_cycle_from_the_web_with_tank_estimates_FPL_013_FPL_014_FPL_020()
    {
        var c = await api.ClientAsync("gestor");
        var dep = Today.AddDays(8).AddHours(5);
        var uid = (
            await (await c.PostAsJsonAsync("/api/v1/fps/fishing", Plan(1, dep))).Json(
                HttpStatusCode.Created
            )
        )["uid"]!.GetValue<string>();
        await (
            await c.PutAsJsonAsync(
                $"/api/v1/fps/fishing/{uid}/crew",
                new
                {
                    crew = Crew.Select(x => new { employeeId = x.Emp, jobCategoryId = x.Cat }),
                    supportBoats = new[]
                    {
                        new
                        {
                            boatId = 1,
                            skipperName = "Kianda",
                            crewCount = 3,
                            paymentType = "FISH",
                            agreedAmount = 0,
                            agreedBoxes = 10,
                        },
                    },
                    visitors = new[]
                    {
                        new { fullName = "Inspetor MINPESCAS", purpose = "INSPECTOR" },
                    },
                }
            )
        ).Json(HttpStatusCode.NoContent);

        // FPL-013: só 5 presentes (mínimo 8)
        var few = Crew.Select(
            (x, i) =>
                new
                {
                    employeeId = x.Emp,
                    present = i < 5,
                    absenceReason = i < 5 ? null : "Faltou",
                }
        );
        var p = await (
            await c.PostAsJsonAsync(
                $"/api/v1/fps/fishing/{uid}/start",
                new { fuelLitres = 5000, presences = few }
            )
        ).Json(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("FPL-013", p.RuleIds());

        var all = Crew.Select(x => new { employeeId = x.Emp, present = true });
        var started = await (
            await c.PostAsJsonAsync(
                $"/api/v1/fps/fishing/{uid}/start",
                new
                {
                    departureAt = dep,
                    fuelLitres = 5000,
                    engineHours = 12500,
                    presences = all,
                }
            )
        ).Json();
        Assert.Equal("IN_PROGRESS", started["status"]!.GetValue<string>());

        // planear a escala depois de iniciada já não é possível
        await (await c.PutAsJsonAsync($"/api/v1/fps/fishing/{uid}/crew", CrewBody(Crew))).Json(
            HttpStatusCode.UnprocessableEntity
        );

        var boatUid = (await (await c.GetAsync($"/api/v1/fps/fishing/{uid}")).Json())[
            "supportBoats"
        ]![0]!["uid"]!.GetValue<string>();
        var tanks = (await (await c.GetAsync("/api/v1/fps/vessels/1/tanks")).Json())
            .AsArray()
            .Where(t => t!["tankType"]!.GetValue<string>() == "FISH_HOLD")
            .ToList();
        var done = await (
            await c.PostAsJsonAsync(
                $"/api/v1/fps/fishing/{uid}/complete",
                new
                {
                    returnAt = dep.AddHours(13),
                    landingPortId = 1,
                    fuelLitres = 3100,
                    engineHours = 12513,
                    logNm = 46,
                    tanks = tanks.Select(t => new
                    {
                        tankId = t!["id"]!.GetValue<int>(),
                        fishId = 1,
                        fillPercent = 50m,
                    }),
                    allocations = new[]
                    {
                        new
                        {
                            allocationType = "SUPPORT_BOAT",
                            supportBoatUid = boatUid,
                            fishId = 1,
                            boxes = 10m,
                        },
                    },
                }
            )
        ).Json();
        Assert.Equal("COMPLETED", done["status"]!.GetValue<string>());

        var d = await (await c.GetAsync($"/api/v1/fps/fishing/{uid}")).Json();
        var kg = d["tanks"]!.AsArray().Sum(t => t!["weightKg"]!.GetValue<decimal>());
        Assert.Equal(40m * 0.5m * 800m, kg); // 40 m³ de porões a 50 % × 800 kg/m³
        Assert.All(d["crew"]!.AsArray(), m => Assert.NotNull(m!["disembarkedAt"]));

        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HortoGestDbContext>();
        Assert.Contains(
            (
                await db
                    .OutboxMessage.Where(o => o.ObxEventType == "fps.fishing.completed.v1")
                    .Select(o => o.ObxPayload)
                    .ToListAsync()
            ),
            p => p.Contains(uid)
        );
    }

    [Fact]
    public async Task Vessel_unavailable_turns_planned_fishing_pending_and_back_FPL_005()
    {
        var c = await api.ClientAsync("gestor");
        const string planned = "01926000-0000-7000-8000-0000000f0102";
        var r = await (
            await c.PostAsJsonAsync(
                "/api/v1/fps/vessels/1/status",
                new { statusId = 5, reason = "Docagem não planeada" }
            )
        ).Json();
        try
        {
            var f = await (await c.GetAsync($"/api/v1/fps/fishing/{planned}")).Json();
            Assert.Equal("PENDING", f["fishing"]!["status"]!.GetValue<string>());
            Assert.Contains(r["affectedFishing"]!.AsArray(), x =>
                x!["fisUid"]!.GetValue<string>() == planned
            );
            var notes = await (await c.GetAsync("/api/v1/plt/notifications")).Json();
            Assert.Contains(notes["items"]!.AsArray(), n =>
                n!["type"]!.GetValue<string>() == "FISHING_PENDING"
            );
        }
        finally
        {
            await (
                await c.PostAsJsonAsync(
                    "/api/v1/fps/vessels/1/status",
                    new { statusId = 3, reason = "Operacional" }
                )
            ).Json();
        }
        var back = await (await c.GetAsync($"/api/v1/fps/fishing/{planned}")).Json();
        Assert.Equal("PLANNED", back["fishing"]!["status"]!.GetValue<string>());
        var history = await (await c.GetAsync("/api/v1/fps/vessels/1/history")).Json();
        Assert.NotEmpty(history["status"]!.AsArray());
    }

    [Fact]
    public async Task Weather_refresh_stores_forecast_and_evaluates_risk_FPS_RF_006()
    {
        var c = await api.ClientAsync("gestor");
        await (await c.PostAsync("/api/v1/fps/environment/refresh", null)).Json();
        Assert.True(FakeOpenMeteo.Calls >= 2);
        var from = Today.AddDays(1);
        var fc = await (
            await c.GetAsync(
                $"/api/v1/fps/environment/forecast?areaId=1&from={from:O}&to={from.AddDays(1):O}"
            )
        ).Json();
        Assert.Contains(fc["climate"]!.AsArray(), p => p!["beaufort"]?.GetValue<short>() >= 7);
        Assert.Equal("RED", fc["riskLevel"]!.GetValue<string>());
        Assert.Contains("Open-Meteo", fc["attribution"]!.GetValue<string>());
    }

    [Fact]
    public async Task Employees_absence_registration_warns_about_scheduled_fishing_FPL_012()
    {
        var c = await api.ClientAsync("gestor");
        var start = DateOnly.FromDateTime(Today.AddDays(2));
        var r = await (
            await c.PostAsJsonAsync(
                "/api/v1/fps/employees/9/absences",
                new
                {
                    absenceType = "SICK_LEAVE",
                    startDate = start,
                    endDate = start.AddDays(1),
                }
            )
        ).Json();
        Assert.Contains(r["warnings"]!.AsArray(), w =>
            w!["ruleId"]!.GetValue<string>() == "FPL-012"
        );
        await (await c.DeleteAsync($"/api/v1/fps/employees/9/absences/{r["uid"]}")).Json(
            HttpStatusCode.NoContent
        );
        var list = await (
            await c.GetAsync("/api/v1/fps/employees?crewOnly=true&status=ACTIVE")
        ).Json();
        Assert.DoesNotContain(list.AsArray(), e =>
            e!["status"]!.GetValue<string>() == "TERMINATED"
        );
    }

    [Fact]
    public async Task Crew_check_validates_schedule_without_saving_FPL_012_FPL_021()
    {
        var c = await api.ClientAsync("gestor");
        var dep = Today.AddDays(13).AddHours(5);
        var bad = await (
            await c.PostAsJsonAsync(
                "/api/v1/fps/fishing/crew-check",
                new
                {
                    plannedDepartureAt = dep,
                    plannedReturnAt = dep.AddHours(12),
                    crew = new[]
                    {
                        new { employeeId = 11, jobCategoryId = 4 },
                        new { employeeId = 3, jobCategoryId = 2 },
                    },
                }
            )
        ).Json();
        Assert.False(bad["ok"]!.GetValue<bool>());
        Assert.Contains("FPL-012", bad.RuleIds());
        Assert.Contains("FPL-021", bad.RuleIds());
        var good = await (
            await c.PostAsJsonAsync(
                "/api/v1/fps/fishing/crew-check",
                new
                {
                    plannedDepartureAt = dep,
                    plannedReturnAt = dep.AddHours(12),
                    crew = new[] { new { employeeId = 5, jobCategoryId = 4 } },
                }
            )
        ).Json();
        Assert.True(good["ok"]!.GetValue<bool>());
    }
}
