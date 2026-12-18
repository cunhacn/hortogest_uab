/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Net;
using System.Net.Http.Json;
using HortoGest.Api.Tests.Support;

namespace HortoGest.Api.Tests;

/// <summary>EMD (ADR-EMD-05): catálogo e metas, recálculo dos instantâneos, alertas, painel, séries, comparação, exportação e painéis.</summary>
[Collection("api")]
public sealed class EmdTests(ApiFactory api)
{
    [Fact]
    public async Task Targets_snapshots_alerts_and_dashboards_UC_EMD_01_08()
    {
        var dir = await api.ClientAsync("direcao");
        var kpis = (await (await dir.GetAsync("/api/v1/emd/kpis")).Json()).AsArray();
        Assert.Contains(kpis, k =>
            k!["code"]!.GetValue<string>() == "REVENUE_NET" && k["calculated"]!.GetValue<bool>()
        );

        // meta inalcançável → alerta crítico no recálculo (UC-EMD-04b, 06, 08)
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(1));
        var target = new
        {
            kpiCode = "REVENUE_NET",
            vesselId = (int?)null,
            periodStart = today.AddDays(-29),
            periodEnd = today.AddDays(30),
            targetValue = 1e12m,
            warningValue = 5e11m,
            criticalValue = 1e11m,
        };
        var id = (
            await (await dir.PostAsJsonAsync("/api/v1/emd/targets", target)).Json(
                HttpStatusCode.Created
            )
        )["id"]!.GetValue<int>();
        Assert.Contains(
            "EMD-RF-004",
            (
                await (await dir.PostAsJsonAsync("/api/v1/emd/targets", target)).Json(
                    HttpStatusCode.UnprocessableEntity
                )
            ).RuleIds()
        );
        var run = await (await dir.PostAsync("/api/v1/emd/recalc", null)).Json();
        Assert.True(run["snapshots"]!["today"]!.GetValue<int>() > 0);
        var alerts = (await (await dir.GetAsync("/api/v1/emd/alerts?open=true")).Json()).AsArray();
        var alert = alerts.First(a => a!["targetId"]!.GetValue<int>() == id)!;
        Assert.Equal("CRITICAL", alert["level"]!.GetValue<string>());
        Assert.Equal(
            0,
            (await (await dir.PostAsync("/api/v1/emd/recalc", null)).Json())["alerts"]![
                "raised"
            ]!.GetValue<int>()
        ); // um alerta por meta, período e nível
        await (await dir.PostAsync($"/api/v1/emd/alerts/{alert["id"]}/ack", null)).Json(
            HttpStatusCode.NoContent
        );

        // painel, série, comparação e exportação (UC-EMD-01, 02, 03, 07)
        var board = (await (await dir.GetAsync("/api/v1/emd/dashboard")).Json())["kpis"]!.AsArray();
        Assert.Equal(
            "CRITICAL",
            board.First(k => k!["code"]!.GetValue<string>() == "REVENUE_NET")![
                "state"
            ]!.GetValue<string>()
        );
        Assert.NotEmpty(
            (await (await dir.GetAsync("/api/v1/emd/kpis/REVENUE_NET/series")).Json()).AsArray()
        );
        Assert.NotEmpty(
            (await (await dir.GetAsync("/api/v1/emd/kpis/TRIP_MARGIN/compare")).Json()).AsArray()
        );
        var csv = await dir.GetAsync("/api/v1/emd/export.csv");
        Assert.Equal("text/csv", csv.Content.Headers.ContentType!.MediaType);

        // painéis: o autor altera; os outros só veem os partilhados (UC-EMD-05)
        var dsh = (
            await (
                await dir.PostAsJsonAsync(
                    "/api/v1/emd/dashboards",
                    new
                    {
                        name = "Direção",
                        isShared = true,
                        isDefault = true,
                        widgets = new[]
                        {
                            new
                            {
                                kpiCode = "REVENUE_NET",
                                visual = "STAT",
                                layout = "{\"x\":0,\"y\":0}",
                                filters = (string?)null,
                            },
                        },
                    }
                )
            ).Json(HttpStatusCode.Created)
        )["id"]!.GetValue<int>();
        Assert.Contains(
            "EMD-RF-005",
            (
                await (
                    await dir.PostAsJsonAsync(
                        "/api/v1/emd/dashboards",
                        new
                        {
                            name = "X",
                            isShared = false,
                            isDefault = false,
                            widgets = new[]
                            {
                                new
                                {
                                    kpiCode = "REVENUE_NET",
                                    visual = "PIE",
                                    layout = "{}",
                                    filters = (string?)null,
                                },
                            },
                        }
                    )
                ).Json(HttpStatusCode.UnprocessableEntity)
            ).RuleIds()
        );
        var fin = await api.ClientAsync("tesouraria"); // Financeiro ("financeiro" é bloqueado no teste de tentativas falhadas)
        Assert.Contains(
            (await (await fin.GetAsync("/api/v1/emd/dashboards")).Json()).AsArray(),
            d => d!["id"]!.GetValue<int>() == dsh && !d["mine"]!.GetValue<bool>()
        );
        Assert.Contains(
            "EMD-RF-005",
            (
                await (await fin.DeleteAsync($"/api/v1/emd/dashboards/{dsh}")).Json(
                    HttpStatusCode.UnprocessableEntity
                )
            ).RuleIds()
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await fin.PostAsync("/api/v1/emd/recalc", null)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await (await api.ClientAsync("vendedora")).GetAsync("/api/v1/emd/dashboard")
            ).StatusCode
        );
        await (await dir.DeleteAsync($"/api/v1/emd/dashboards/{dsh}")).Json(
            HttpStatusCode.NoContent
        );
        await (await dir.DeleteAsync($"/api/v1/emd/targets/{id}")).Json(
            HttpStatusCode.UnprocessableEntity
        ); // tem alertas
    }
}
