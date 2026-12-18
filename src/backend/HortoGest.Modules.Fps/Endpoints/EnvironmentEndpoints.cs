/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Modules.Fps.Services;
using HortoGest.Platform.Http;
using HortoGest.Platform.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Endpoints;

public static class EnvironmentEndpoints
{
    public static void MapEnvironment(this IEndpointRouteBuilder app)
    {
        var g = app.MapApiGroup("/fps/environment", "FPS — Ambiente")
            .RequireAuthorization(Policies.FpsRead);
        g.MapGet("/areas", async (HortoGestDbContext db) =>
            Results.Ok(
                await db
                    .FishingArea.AsNoTracking()
                    .Where(a => a.FiaIsActive)
                    .OrderBy(a => a.FiaName)
                    .Select(a => new
                    {
                        id = a.FiaId,
                        name = a.FiaName,
                        faoArea = a.FiaFaoAreaCode,
                        lat = a.FiaCenterLat,
                        lon = a.FiaCenterLon,
                        depthMin = a.FiaDepthMinM,
                        depthMax = a.FiaDepthMaxM,
                        basePortId = a.FiaBasePorId,
                        basePort = a.FiaBasePor != null ? a.FiaBasePor.PorName : null,
                        distanceNm = a.FiaDistanceFromPortNm,
                    })
                    .ToListAsync()
            )
        );

        g.MapGet(
            "/forecast",
            async (
                int areaId,
                DateTime? from,
                DateTime? to,
                HortoGestDbContext db,
                EligibilityService svc
            ) =>
            {
                var f = from?.ToUniversalTime() ?? DateTime.UtcNow.AddHours(-1);
                var t = to?.ToUniversalTime() ?? f.AddDays(3);
                var area = await db
                    .FishingArea.AsNoTracking()
                    .FirstOrDefaultAsync(a => a.FiaId == areaId);
                if (area is null)
                    return Problems.NotFound("Zona de pesca");
                var climate = await db
                    .ClimateInfo.AsNoTracking()
                    .Where(c => c.CliFiaId == areaId && c.CliValidAt >= f && c.CliValidAt <= t)
                    .OrderBy(c => c.CliValidAt)
                    .Select(c => new
                    {
                        at = c.CliValidAt,
                        windKn = c.CliWindSpeedKn,
                        gustKn = c.CliWindGustKn,
                        windDir = c.CliWindDirDeg,
                        beaufort = c.CliBeaufort,
                        waveM = c.CliWaveHeightM,
                        wavePeriodS = c.CliWavePeriodS,
                        swellM = c.CliSwellHeightM,
                        seaTempC = c.CliSeaSurfaceTempC,
                        precipitationMm = c.CliPrecipitationMm,
                        observed = c.CliIsObserved,
                        issuedAt = c.CliIssuedAt,
                    })
                    .ToListAsync();
                var currents = await db
                    .SeaCurrentsInfo.AsNoTracking()
                    .Where(c => c.SciFiaId == areaId && c.SciValidAt >= f && c.SciValidAt <= t)
                    .OrderBy(c => c.SciValidAt)
                    .Select(c => new
                    {
                        at = c.SciValidAt,
                        velocityKn = c.SciVelocityKn,
                        directionDeg = c.SciDirectionDeg,
                        seaLevelM = c.SciSeaLevelM,
                    })
                    .ToListAsync();
                var tides = area.FiaBasePorId is { } p
                    ? await db
                        .SeaTidesInfo.AsNoTracking()
                        .Where(x => x.StiPorId == p && x.StiEventAt >= f && x.StiEventAt <= t)
                        .OrderBy(x => x.StiEventAt)
                        .Select(x => new
                        {
                            at = x.StiEventAt,
                            type = x.StiEventType,
                            heightM = x.StiHeightM,
                            coefficient = x.StiCoefficient,
                            moonPhase = x.StiMoonPhase,
                            activity = x.StiFishActivityIndex,
                        })
                        .Cast<object>()
                        .ToListAsync()
                    : [];
                return Results.Ok(
                    new
                    {
                        area = new { id = area.FiaId, name = area.FiaName },
                        riskLevel = await svc.RiskAsync(areaId, f, t),
                        climate,
                        currents,
                        tides,
                        attribution = "Dados meteorológicos: Open-Meteo.com (DWD, MeteoFrance). Correntes/marés SMOC não adequadas à navegação costeira.",
                    }
                );
            }
        );

        g.MapPost("/refresh", async (WeatherForecastService env, CancellationToken ct) =>
                Results.Ok(await env.RunAsync(ct))
            )
            .RequireAuthorization(Policies.FpsWrite);
    }
}
