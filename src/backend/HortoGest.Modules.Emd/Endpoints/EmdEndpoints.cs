/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Globalization;
using System.Security.Claims;
using System.Text;
using HortoGest.Infrastructure.Data;
using HortoGest.Modules.Emd.Contracts;
using HortoGest.Modules.Emd.Jobs;
using HortoGest.Modules.Emd.Services;
using HortoGest.Platform.Http;
using HortoGest.Platform.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Emd.Endpoints;

/// <summary>API do EMD (/api/v1/emd): painel, séries, comparação, exportação, catálogo e metas, painéis e alertas.</summary>
public static class EmdEndpoints
{
    private static (DateOnly From, DateOnly To) Period(DateOnly? from, DateOnly? to)
    {
        var end = to ?? DateOnly.FromDateTime(DateTime.UtcNow.AddHours(1));
        return (from ?? end.AddDays(-(KpiSnapshotService.WindowDays - 1)), end);
    }

    public static void MapEmdEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapApiGroup("/emd", "EMD — Indicadores").RequireAuthorization(Policies.EmdRead);
        var cfg = g.MapGroup("").RequireAuthorization(Policies.EmdConfig);

        // UC-EMD-01/02/03/07: consultas
        g.MapGet("/dashboard", async (EmdQueries q, DateOnly? from, DateOnly? to, int? vesselId) =>
        {
            var (f, t) = Period(from, to);
            return Results.Ok(
                new
                {
                    from = f,
                    to = t,
                    vesselId,
                    kpis = await q.DashboardAsync(f, t, vesselId),
                }
            );
        });
        g.MapGet(
            "/kpis/{code}/series",
            async (string code, EmdQueries q, DateOnly? from, DateOnly? to, int? vesselId) =>
            {
                var (f, t) = Period(
                    from ?? DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-180),
                    to
                );
                return Results.Ok(await q.SeriesAsync(code.ToUpperInvariant(), f, t, vesselId));
            }
        );
        g.MapGet(
            "/kpis/{code}/compare",
            async (string code, EmdQueries q, DateOnly? from, DateOnly? to) =>
            {
                var (f, t) = Period(from, to);
                return Results.Ok(await q.CompareAsync(code.ToUpperInvariant(), f, t));
            }
        );
        g.MapGet("/export.csv", async (EmdQueries q, DateOnly? from, DateOnly? to, int? vesselId) =>
        {
            var (f, t) = Period(from, to);
            var pt = new NumberFormatInfo
            {
                NumberDecimalSeparator = ",",
                NumberGroupSeparator = "",
            };
            var sb = new StringBuilder("Indicador;Designação;Unidade;Valor;Meta;Estado\r\n");
            foreach (var k in await q.DashboardAsync(f, t, vesselId))
                sb.AppendJoin(
                        ';',
                        [
                            k.Code,
                            k.Name,
                            k.Unit ?? "",
                            k.Value?.ToString("0.##", pt) ?? "",
                            k.Target?.ToString("0.##", pt) ?? "",
                            k.State ?? "",
                        ]
                    )
                    .Append("\r\n");
            return Results.File(
                Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray(),
                "text/csv; charset=utf-8",
                $"indicadores_{f:yyyyMMdd}_{t:yyyyMMdd}.csv"
            );
        });

        // UC-EMD-04a/04b: catálogo e metas
        g.MapGet("/kpis", async (HortoGestDbContext db) =>
            Results.Ok(
                await db
                    .KpiDefinition.AsNoTracking()
                    .OrderBy(k => k.KpiPerspective)
                    .ThenBy(k => k.KpiCode)
                    .Select(k => new
                    {
                        code = k.KpiCode,
                        name = k.KpiName,
                        description = k.KpiDescription,
                        formula = k.KpiFormula,
                        unit = k.KpiUnitLabel,
                        perspective = k.KpiPerspective,
                        type = k.KpiIndicatorType,
                        direction = k.KpiDirection,
                        sourceView = k.KpiSourceView,
                        isActive = k.KpiIsActive,
                        calculated = EmdQueries.Supported.Contains(k.KpiCode),
                    })
                    .ToListAsync()
            )
        );
        cfg.MapPut(
            "/kpis/{code}",
            async (string code, KpiDefinitionInput i, KpiDefinitionService svc) =>
            {
                await svc.SaveAsync(code, i);
                return Results.NoContent();
            }
        );
        g.MapGet("/targets", async (HortoGestDbContext db, string? kpiCode) =>
            Results.Ok(
                await db
                    .KpiTarget.AsNoTracking()
                    .Where(t => kpiCode == null || t.KptKpiCode == kpiCode)
                    .OrderBy(t => t.KptKpiCode)
                    .ThenByDescending(t => t.KptPeriodStart)
                    .Select(t => new
                    {
                        id = t.KptId,
                        kpiCode = t.KptKpiCode,
                        vesselId = t.KptVslId,
                        periodStart = t.KptPeriodStart,
                        periodEnd = t.KptPeriodEnd,
                        target = t.KptTargetValue,
                        warning = t.KptWarningValue,
                        critical = t.KptCriticalValue,
                    })
                    .ToListAsync()
            )
        );
        cfg.MapPost("/targets", async (KpiTargetInput i, KpiTargetService svc) =>
            Results.Created("", new { id = await svc.SaveAsync(null, i) })
        );
        cfg.MapPut("/targets/{id:int}", async (int id, KpiTargetInput i, KpiTargetService svc) =>
        {
            await svc.SaveAsync(id, i);
            return Results.NoContent();
        });
        cfg.MapDelete("/targets/{id:int}", async (int id, KpiTargetService svc) =>
        {
            await svc.DeleteAsync(id);
            return Results.NoContent();
        });

        // UC-EMD-05: painéis (os do utilizador e os partilhados)
        g.MapGet("/dashboards", async (HortoGestDbContext db, ClaimsPrincipal user) =>
        {
            var me = user.UserId();
            return Results.Ok(
                await db
                    .Dashboard.AsNoTracking()
                    .Where(d => d.DshOwnerUsrId == me || d.DshIsShared)
                    .OrderBy(d => d.DshName)
                    .Select(d => new
                    {
                        id = d.DshId,
                        name = d.DshName,
                        isShared = d.DshIsShared,
                        isDefault = d.DshIsDefault,
                        mine = d.DshOwnerUsrId == me,
                        widgets = d
                            .DashboardWidget.OrderBy(w => w.DswId)
                            .Select(w => new
                            {
                                kpiCode = w.DswKpiCode,
                                visual = w.DswVisual,
                                layout = w.DswLayout,
                                filters = w.DswFilters,
                            })
                            .ToList(),
                    })
                    .ToListAsync()
            );
        });
        g.MapPost(
            "/dashboards",
            async (DashboardInput i, DashboardService svc, ClaimsPrincipal user) =>
                Results.Created("", new { id = await svc.SaveAsync(null, i, user.UserId()!.Value) })
        );
        g.MapPut(
            "/dashboards/{id:int}",
            async (int id, DashboardInput i, DashboardService svc, ClaimsPrincipal user) =>
            {
                await svc.SaveAsync(id, i, user.UserId()!.Value);
                return Results.NoContent();
            }
        );
        g.MapDelete(
            "/dashboards/{id:int}",
            async (int id, DashboardService svc, ClaimsPrincipal user) =>
            {
                await svc.DeleteAsync(id, user.UserId()!.Value);
                return Results.NoContent();
            }
        );

        // UC-EMD-06/08: alertas e recálculo
        g.MapGet("/alerts", async (HortoGestDbContext db, bool? open) =>
            Results.Ok(
                await db
                    .KpiAlert.AsNoTracking()
                    .Where(a => open != true || a.KalAcknowledgedAt == null)
                    .OrderByDescending(a => a.KalRaisedAt)
                    .Take(200)
                    .Select(a => new
                    {
                        id = a.KalId,
                        kpiCode = a.KalKpiCode,
                        kpi = a.KalKpiCodeNavigation.KpiName,
                        targetId = a.KalKptId,
                        vesselId = a.KalVslId,
                        periodStart = a.KalPeriodStart,
                        level = a.KalLevel,
                        value = a.KalValue,
                        raisedAt = a.KalRaisedAt,
                        acknowledgedAt = a.KalAcknowledgedAt,
                    })
                    .ToListAsync()
            )
        );
        g.MapPost("/alerts/{id:int}/ack", async (int id, KpiAlertService svc) =>
        {
            await svc.AcknowledgeAsync(id);
            return Results.NoContent();
        });
        cfg.MapPost("/recalc", async (EmdJobs jobs) =>
            Results.Ok(
                new
                {
                    snapshots = await jobs.RecalcAsync(default),
                    alerts = await jobs.AlertsAsync(default),
                }
            )
        );
    }
}
