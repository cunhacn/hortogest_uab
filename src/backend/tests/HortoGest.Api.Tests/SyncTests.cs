/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using HortoGest.Api.Tests.Support;
using HortoGest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HortoGest.Api.Tests;

/// <summary>Protocolo de sincronização da app de bordo (PLT-RF-007, PLTR-005): âmbito, idempotência, merge, regras a bordo.</summary>
[Collection("api")]
public sealed class SyncTests(ApiFactory api)
{
    private const string Fishing = "01926000-0000-7000-8000-0000000f0101"; // Hortomar I, hoje+2, com tripulação
    private const string Other = "01926000-0000-7000-8000-0000000f0102";
    private const string OtherVessel = "01926000-0000-7000-8000-0000000f0201";

    private Task<HttpClient> Tablet() => api.ClientAsync("mestre", DemoSeeder.DemoTabletId);

    private static JsonObject M(
        string table,
        object key,
        char op,
        JsonObject changed,
        int? baseVersion = null,
        JsonObject? @base = null,
        Guid? id = null
    ) =>
        new()
        {
            ["mutationUid"] = (id ?? Guid.CreateVersion7()).ToString(),
            ["table"] = table,
            ["key"] = key.ToString(),
            ["op"] = op.ToString(),
            ["baseVersion"] = baseVersion,
            ["changed"] = changed,
            ["base"] = @base,
            ["clientAt"] = DateTime.UtcNow,
        };

    private static async Task<JsonArray> Push(HttpClient c, params JsonObject[] mutations)
    {
        var res = await (
            await c.PostAsJsonAsync(
                "/api/v1/sync/push",
                new JsonObject
                {
                    ["batchUid"] = Guid.CreateVersion7().ToString(),
                    ["mutations"] = new JsonArray(mutations),
                }
            )
        ).Json();
        return res["results"]!.AsArray();
    }

    private static async Task<List<JsonNode>> PullAll(HttpClient c)
    {
        var all = new List<JsonNode>();
        long since = 0;
        while (true)
        {
            var p = await (await c.GetAsync($"/api/v1/sync/pull?since={since}&limit=200")).Json();
            all.AddRange(p["changes"]!.AsArray()!);
            since = p["nextSince"]!.GetValue<long>();
            if (!p["hasMore"]!.GetValue<bool>())
                return all;
        }
    }

    [Fact]
    public async Task Reference_bundle_and_pull_are_limited_to_the_device_vessel()
    {
        var c = await Tablet();
        var r = await (await c.GetAsync("/api/v1/sync/reference")).Json();
        Assert.Equal("Hortomar I", r["vessel"]!["name"]!.GetValue<string>());
        Assert.Equal(3, r["tanks"]!.AsArray().Count);
        Assert.Contains(r["eventTypes"]!.AsArray(), t =>
            t!["category"]!.GetValue<string>() == "BREAKDOWN"
        );

        var changes = await PullAll(c);
        var fishing = changes
            .Where(x => x["table"]!.GetValue<string>() == "FISHING")
            .Select(x => x["row"]!["fis_uid"]!.GetValue<string>())
            .ToList();
        Assert.Contains(Fishing, fishing);
        Assert.DoesNotContain(OtherVessel, fishing);
        Assert.Contains(changes, x =>
            x["table"]!.GetValue<string>() == "FISHING_CREW"
            && x["row"]!["fsc_fis_uid"]!.GetValue<string>() == Fishing
        );
    }

    [Fact]
    public async Task Tablet_last_minute_crew_waits_for_the_departure_FPS_RF_002e()
    {
        var c = await Tablet();
        static string Rule(JsonNode r) =>
            r["ruleViolations"]!.AsArray()[0]!["ruleId"]!.GetValue<string>();
        // protocolo v1 (ADR-054): o tripulante de última hora fica na caixa de entrada até à partida; a escala planeada não muda a bordo
        var ins = (
            await Push(
                c,
                M(
                    "FISHING_CREW",
                    Guid.CreateVersion7(),
                    'I',
                    new JsonObject
                    {
                        ["fsc_fis_uid"] = Other,
                        ["fsc_emp_id"] = 2,
                        ["fsc_ejc_id"] = 4,
                        ["fsc_is_planned"] = true,
                    }
                )
            )
        )[0]!;
        Http.Applied(ins);
        var web = await api.ClientAsync("gestor");
        var detail = await (await web.GetAsync($"/api/v1/fps/fishing/{Other}")).Json();
        Assert.DoesNotContain(detail["crew"]!.AsArray(), x =>
            x!["employeeId"]!.GetValue<int>() == 2
        );
        // depois de concluída a pesca já não se altera a tripulação
        var done = (await PullAll(c))
            .Select(x => x["row"]!)
            .First(r => r["fis_status"]?.GetValue<string>() == "COMPLETED")[
            "fis_uid"
        ]!.GetValue<string>();
        var late = (
            await Push(
                c,
                M(
                    "FISHING_CREW",
                    Guid.CreateVersion7(),
                    'I',
                    new JsonObject
                    {
                        ["fsc_fis_uid"] = done,
                        ["fsc_emp_id"] = 11,
                        ["fsc_ejc_id"] = 4,
                    }
                )
            )
        )[0]!;
        Assert.Equal("REJECTED", late["status"]!.GetValue<string>());
        Assert.Equal("FPS-RF-002.e", Rule(late));
        // o plano da pesca é só de leitura a bordo (PLT-RF-007)
        var plan = (
            await Push(
                c,
                M("FISHING", Other, 'U', new JsonObject { ["fis_remarks"] = "Rede reparada" })
            )
        )[0]!;
        Assert.Equal("REJECTED", plan["status"]!.GetValue<string>());
    }

    [Fact]
    public async Task Push_is_idempotent_and_rejects_out_of_scope_and_non_writable_columns()
    {
        var c = await Tablet();
        // barco de apoio da pesca (coluna que o tablet pode alterar)
        var boat = (await PullAll(c)).Last(x =>
            x["table"]!.GetValue<string>() == "FISHING_SUPPORT_BOATS"
            && x["row"]!["fsb_uid"]!.GetValue<string>() == "01a1804e-776f-7571-98c9-0d4d55cfd7df"
        )["row"]!;
        var id = Guid.CreateVersion7();
        var m = M(
            "FISHING_SUPPORT_BOATS",
            boat["fsb_uid"]!,
            'U',
            new JsonObject { ["fsb_crew_count"] = 4 },
            boat["fsb_row_version"]!.GetValue<int>(),
            id: id
        );
        var first = (await Push(c, m))[0]!;
        Http.Applied(first);
        var again = (await Push(c, (JsonObject)m.DeepClone()))[0]!;
        Assert.True(
            JsonNode.DeepEquals(first, again),
            $"{first.ToJsonString()} != {again.ToJsonString()}"
        );

        var scope = (
            await Push(c, M("FISHING", OtherVessel, 'U', new JsonObject { ["fis_remarks"] = "x" }))
        )[0]!;
        Assert.Equal("REJECTED", scope["status"]!.GetValue<string>());
        Assert.Contains(
            "PLTR-003",
            scope["ruleViolations"]!.AsArray().Select(v => v!["ruleId"]!.GetValue<string>())
        );

        var col = (
            await Push(c, M("FISHING", Fishing, 'U', new JsonObject { ["fis_vsl_id"] = 2 }))
        )[0]!;
        Assert.Equal("REJECTED", col["status"]!.GetValue<string>());
    }

    [Fact]
    public async Task Concurrent_edit_is_merged_field_by_field_and_server_wins_on_conflict_PLTR_005()
    {
        const string Boat = "01a1804e-776e-7992-a18e-d4cc1dde51f1"; // barco de apoio da pesca da Hortomar I
        var c = await Tablet();
        var row = (await PullAll(c)).Last(x =>
            x["table"]!.GetValue<string>() == "FISHING_SUPPORT_BOATS"
            && x["row"]!["fsb_uid"]!.GetValue<string>() == Boat
        )["row"]!.AsObject();
        var baseVersion = row["fsb_row_version"]!.GetValue<int>();

        // entretanto, no escritório, o gestor altera o responsável do barco de apoio
        await using (var scope = api.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HortoGestDbContext>();
            // alteração pela aplicação (com carimbo de versão — ADR-041); um ExecuteUpdate em massa não passa pelas regras
            (
                await db.FishingSupportBoats.FirstAsync(f => f.FsbUid == Guid.Parse(Boat))
            ).FsbSkipperName = "Responsável Kianda (substituto)";
            await db.SaveChangesAsync();
        }

        var r = (
            await Push(
                c,
                M(
                    "FISHING_SUPPORT_BOATS",
                    Boat,
                    'U',
                    new JsonObject { ["fsb_skipper_name"] = "Mestre Kianda" },
                    baseVersion,
                    new JsonObject { ["fsb_skipper_name"] = row["fsb_skipper_name"]?.DeepClone() }
                )
            )
        )[0]!;
        Assert.Equal("CONFLICT", r["status"]!.GetValue<string>());
        Assert.Contains(
            "fsb_skipper_name",
            r["conflicts"]!.AsArray().Select(x => x!.GetValue<string>())
        );
        Assert.Equal(
            "Responsável Kianda (substituto)",
            r["row"]!["fsb_skipper_name"]!.GetValue<string>()
        );

        var notes = await (
            await (await api.ClientAsync("gestor")).GetAsync("/api/v1/plt/notifications")
        ).Json();
        Assert.Contains(notes["items"]!.AsArray(), n =>
            n!["type"]!.GetValue<string>() == "SYNC_CONFLICT"
        );
    }

    [Fact]
    public async Task Onboard_cycle_start_hauls_tanks_finish_and_breakdown_FPL_013_015_014_019()
    {
        await using (var scope = api.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HortoGestDbContext>();
            // risco vermelho pela previsão da zona de pesca (FPL-015): o risco é calculado na partida, não gravado na pesca
            await db
                .Fishing.Where(f => f.FisUid == Guid.Parse(Fishing) && f.FisPlannedFiaId == null)
                .ExecuteUpdateAsync(s => s.SetProperty(f => f.FisPlannedFiaId, 1));
            var area = await db
                .Fishing.Where(f => f.FisUid == Guid.Parse(Fishing))
                .Select(f => f.FisPlannedFiaId)
                .FirstAsync();
            foreach (var h in new[] { -1, 0, 1, 2 })
                db.ClimateInfo.Add(
                    new HortoGest.Infrastructure.Data.Entities.Fps.ClimateInfo
                    {
                        CliFiaId = area,
                        CliLatitude = -8.6m,
                        CliLongitude = 13.1m,
                        CliValidAt = DateTime.UtcNow.AddHours(h),
                        CliIssuedAt = DateTime.UtcNow,
                        CliWindSpeedKn = 35,
                        CliWaveHeightM = 3.5m,
                        CliSource = "OPEN_METEO",
                    }
                );
            await db.SaveChangesAsync();
        }
        var c = await Tablet();
        var pulled = await PullAll(c);
        var crew = pulled
            .Where(x =>
                x["table"]!.GetValue<string>() == "FISHING_CREW"
                && x["row"]!["fsc_fis_uid"]!.GetValue<string>() == Fishing
            )
            .Select(x => x["row"]!)
            .ToList();
        var now = DateTime.UtcNow.AddMinutes(-90);

        // presenças + início sem justificação do risco vermelho → FPL-015
        var presences = crew.Select(m =>
                M(
                    "FISHING_CREW",
                    m["fsc_uid"]!,
                    'U',
                    new JsonObject { ["fsc_present"] = true, ["fsc_boarded_at"] = now }
                )
            )
            .ToArray();
        Assert.All(await Push(c, presences), Http.Applied);
        var start = new JsonObject
        {
            ["fis_status"] = "IN_PROGRESS",
            ["fis_actual_departure_at"] = now,
        };
        var noReason = (await Push(c, M("FISHING", Fishing, 'U', (JsonObject)start.DeepClone())))[
            0
        ]!;
        Assert.Contains(
            "FPL-015",
            noReason["ruleViolations"]!.AsArray().Select(v => v!["ruleId"]!.GetValue<string>())
        );

        // o gestor regista a autorização no plano (ADR-FPS-06); a partida do tablet passa a ser aceite
        await (
            await (await api.ClientAsync("gestor")).PostAsJsonAsync(
                $"/api/v1/fps/fishing/{Fishing}/red-risk-authorization",
                new
                {
                    reasonCode = "OTHER",
                    reasonText = "Autorizado pelo gestor por telefone (vento a diminuir)",
                }
            )
        ).Json(System.Net.HttpStatusCode.NoContent);
        start["fis_remarks"] = "Partida autorizada pelo gestor";
        var departure = new JsonObject
        {
            ["fsd_fis_uid"] = Fishing,
            ["fsd_recorded_at"] = now,
            ["fsd_phase"] = "DEPARTURE",
            ["fsd_fuel_level_l"] = 4800,
            ["fsd_engine_hours"] = 12600,
        };
        var started = await Push(
            c,
            M("FISHING", Fishing, 'U', (JsonObject)start.DeepClone()),
            M("FISHING_DETAILS", Guid.CreateVersion7(), 'I', departure)
        );
        Assert.All(started, Http.Applied);

        var tank = (await (await c.GetAsync("/api/v1/sync/reference")).Json())["tanks"]![0]!;
        var haul = new JsonObject
        {
            ["fop_fis_uid"] = Fishing,
            ["fop_seq_no"] = 1,
            ["fop_fgt_id"] = 1,
            ["fop_fia_id"] = 1,
            ["fop_start_at"] = now.AddMinutes(30),
            ["fop_end_at"] = now.AddMinutes(60),
            ["fop_main_fsh_id"] = 1,
            ["fop_estimated_catch_kg"] = 9000,
        };
        var fill = new JsonObject
        {
            ["ftv_fis_uid"] = Fishing,
            ["ftv_vtd_id"] = tank["id"]!.GetValue<int>(),
            ["ftv_fsh_id"] = 1,
            ["ftv_fill_percent"] = 75,
            ["ftv_estimated_volume_m3"] = 12,
            ["ftv_estimated_weight_kg"] = 9600,
            ["ftv_estimated_boxes"] = 384,
        };
        var pos = new JsonObject
        {
            ["vpo_vsl_id"] = 1,
            ["vpo_fis_uid"] = Fishing,
            ["vpo_recorded_at"] = now.AddMinutes(45),
            ["vpo_latitude"] = -8.63,
            ["vpo_longitude"] = 13.14,
            ["vpo_source"] = "TABLET_GPS",
        };
        var arrival = new JsonObject
        {
            ["fsd_fis_uid"] = Fishing,
            ["fsd_recorded_at"] = now.AddMinutes(85),
            ["fsd_phase"] = "ARRIVAL",
            ["fsd_fuel_level_l"] = 4300,
        };
        var work = await Push(
            c,
            M("FISHING_OPERATION", Guid.CreateVersion7(), 'I', haul),
            M("FISHING_TANKS_VOLUMES", Guid.CreateVersion7(), 'I', fill),
            M("VESSEL_POSITION", "local-1", 'I', pos),
            M("FISHING_DETAILS", Guid.CreateVersion7(), 'I', arrival)
        );
        Assert.All(work, Http.Applied);

        var finish = (
            await Push(
                c,
                M(
                    "FISHING",
                    Fishing,
                    'U',
                    new JsonObject
                    {
                        ["fis_status"] = "COMPLETED",
                        ["fis_actual_return_at"] = now.AddMinutes(85),
                        ["fis_landing_por_id"] = 1,
                    }
                )
            )
        )[0]!;
        Http.Applied(finish);

        // avaria a bordo → embarcação "Avariada" (FPL-019) e pescas planeadas pendentes (FPL-005)
        var breakdown = new JsonObject
        {
            ["vse_vsl_id"] = 1,
            ["vse_vet_id"] = 5,
            ["vse_description"] = "Avaria no guincho",
            ["vse_status"] = "IN_PROGRESS",
            ["vse_start_at"] = DateTime.UtcNow,
            ["vse_fis_uid"] = Fishing,
        };
        var ev = (await Push(c, M("VESSEL_EVENTS", Guid.CreateVersion7(), 'I', breakdown)))[0]!;
        Http.Applied(ev);
        var maint = (
            await Push(
                c,
                M(
                    "VESSEL_EVENTS",
                    Guid.CreateVersion7(),
                    'I',
                    new JsonObject
                    {
                        ["vse_vsl_id"] = 1,
                        ["vse_vet_id"] = 3,
                        ["vse_description"] = "x",
                        ["vse_status"] = "PLANNED",
                    }
                )
            )
        )[0]!;
        Assert.Contains(
            "FPS-RF-001.d",
            maint["ruleViolations"]!.AsArray().Select(v => v!["ruleId"]!.GetValue<string>())
        );

        var gestor = await api.ClientAsync("gestor");
        try
        {
            var v = await (await gestor.GetAsync("/api/v1/fps/vessels/1")).Json();
            Assert.Equal("BROKEN_DOWN", v["status"]!["code"]!.GetValue<string>());
            var f = await (await gestor.GetAsync($"/api/v1/fps/fishing/{Other}")).Json();
            Assert.Equal("PENDING", f["fishing"]!["status"]!.GetValue<string>());
        }
        finally
        {
            await (
                await gestor.PostAsJsonAsync(
                    "/api/v1/fps/vessels/1/status",
                    new { statusId = 3, reason = "Reparado" }
                )
            ).Json();
        }
        await using var s2 = api.Services.CreateAsyncScope();
        var db2 = s2.ServiceProvider.GetRequiredService<HortoGestDbContext>();
        Assert.Contains(
            (
                await db2
                    .OutboxMessage.Where(o => o.ObxEventType == "fps.fishing.completed.v1")
                    .Select(o => o.ObxPayload)
                    .ToListAsync()
            ),
            p => p.Contains(Fishing)
        );
        Assert.True(await db2.VesselPosition.AnyAsync(p => p.VpoFisUid == Guid.Parse(Fishing)));
    }
}
