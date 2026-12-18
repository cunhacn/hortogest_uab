/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Infrastructure.Persistence;
using HortoGest.Modules.Fps.Clients;
using HortoGest.Platform.Admin;
using HortoGest.Platform.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HortoGest.Modules.Fps.Services;

/// <summary>
/// UC-FPS-13 — previsões meteo-oceânicas por zona de pesca e alertas de risco (FPS-RF-006, FPS-RF-009, FPL-015, ADR-FPS-02).
/// O risco de cada pesca não é gravado: é calculado das previsões guardadas (<see cref="EligibilityService.RiskOfAsync"/>).
/// </summary>
[UseCase("UC-FPS-13")]
[Owns(typeof(ClimateInfo))]
[Owns(typeof(SeaCurrentsInfo))]
[Owns(typeof(SeaTidesInfo))]
public sealed class WeatherForecastService(
    HortoGestDbContext context,
    OpenMeteoClient meteo,
    EligibilityService eligibility,
    SystemParameters par,
    ExternalApiConfigService apis,
    ILogger<WeatherForecastService> log
) : OwnerService(context)
{
    private HortoGestDbContext db => Db;

    public Task<int> RefreshAreaAsync(FishingArea area, CancellationToken ct) =>
        AsOwnerAsync(() => RefreshCoreAsync(area, ct));

    private async Task<int> RefreshCoreAsync(FishingArea area, CancellationToken ct)
    {
        var points = await meteo.ForecastAsync(area.FiaCenterLat, area.FiaCenterLon, 3, ct);
        var issued = DateTime.UtcNow;
        var from = points.Count > 0 ? points.Min(p => p.ValidAt) : issued;
        await db.DeleteEachAsync(
            db.ClimateInfo.Where(c =>
                c.CliFiaId == area.FiaId && !c.CliIsObserved && c.CliValidAt >= from
            ),
            ct
        );
        await db.DeleteEachAsync(
            db.SeaCurrentsInfo.Where(c => c.SciFiaId == area.FiaId && c.SciValidAt >= from),
            ct
        );
        foreach (var p in points)
        {
            short? bf = p.WindKn is { } w
                ? (short)HortoGest.Domain.Fps.FishingRules.Beaufort(w)
                : null; // escala de Beaufort da OMM
            db.ClimateInfo.Add(
                new ClimateInfo
                {
                    CliFiaId = area.FiaId,
                    CliLatitude = area.FiaCenterLat,
                    CliLongitude = area.FiaCenterLon,
                    CliValidAt = p.ValidAt,
                    CliIssuedAt = issued,
                    CliWindSpeedKn = p.WindKn,
                    CliWindGustKn = p.GustKn,
                    CliWindDirDeg = p.WindDir,
                    CliBeaufort = bf,
                    CliWaveHeightM = p.WaveM,
                    CliWavePeriodS = p.WavePeriodS,
                    CliWaveDirDeg = p.WaveDir,
                    CliSwellHeightM = p.SwellM,
                    CliPrecipitationMm = p.PrecipMm,
                    CliAirTempC = p.AirTempC,
                    CliSeaSurfaceTempC = p.SeaTempC,
                    CliPressureHpa = p.PressureHpa,
                    CliSource = "OPEN_METEO",
                    CliModel = "best_match",
                }
            );
            db.SeaCurrentsInfo.Add(
                new SeaCurrentsInfo
                {
                    SciFiaId = area.FiaId,
                    SciLatitude = area.FiaCenterLat,
                    SciLongitude = area.FiaCenterLon,
                    SciValidAt = p.ValidAt,
                    SciIssuedAt = issued,
                    SciVelocityKn = p.CurrentKn,
                    SciDirectionDeg = p.CurrentDir,
                    SciSeaLevelM = p.SeaLevelM,
                    SciSource = "OPEN_METEO",
                }
            );
        }
        await db.SaveChangesAsync(ct);
        return points.Count;
    }

    /// <summary>Atualiza as zonas com pescas nas próximas horas e reavalia o risco; notifica agravamentos (FPS-RF-006).</summary>
    public async Task<object> RunAsync(CancellationToken ct)
    {
        var lead = await par.IntAsync("FPS_WEATHER_ALERT_LEAD_HOURS", 12, ct);
        var now = DateTime.UtcNow;
        var horizon = now.AddHours(Math.Max(lead, 72)); // a previsão obtida cobre 3 dias
        var trips = await db
            .Fishing.Where(f =>
                f.FisPlannedFiaId != null
                && (
                    (
                        f.StatusView!.Status == "PLANNED"
                        && f.FisPlannedDepartureAt <= horizon
                        && f.FisPlannedReturnAt >= now
                    )
                    || f.StatusView!.Status == "IN_PROGRESS"
                )
            )
            .Include(f => f.FisVsl)
            .Include(f => f.StatusView)
            .ToListAsync(ct);
        var areas = trips.Select(t => t.FisPlannedFiaId!.Value).Distinct().ToList();
        int refreshed = 0,
            alerts = 0;
        foreach (var a in await db.FishingArea.Where(x => areas.Contains(x.FiaId)).ToListAsync(ct))
        {
            try
            {
                await RefreshAreaAsync(a, ct);
                refreshed++;
            }
            catch (Exception ex)
                when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                log.LogWarning(ex, "Falha ao obter previsão para a zona {Area}", a.FiaName);
                db.ChangeTracker.Clear();
                await apis.ReportAsync("OPEN_METEO_MARINE", false, ex.Message, ct);
            }
        }
        foreach (var f in trips)
        {
            var from = f.StatusView!.ActualDepartureAt ?? f.FisPlannedDepartureAt;
            var to = f.StatusView.ActualReturnAt ?? f.FisPlannedReturnAt;
            var risk = await eligibility.RiskAsync(f.FisPlannedFiaId!.Value, from, to, ct);
            if (risk is null)
                continue;
            // alerta quando o risco sobe acima do último nível já alertado, dentro do prazo de aviso (FPL-015)
            var key = f.FisUid.ToString();
            var lastAlert = await db
                .Notification.AsNoTracking()
                .Where(n => n.NtfNotificationType == "WEATHER_ALERT" && n.NtfEntityKey == key)
                .OrderByDescending(n => n.NtfSentAt)
                .Select(n => n.NtfSeverity)
                .FirstOrDefaultAsync(ct);
            var previous = lastAlert switch
            {
                "CRITICAL" => "RED",
                "WARNING" => "AMBER",
                _ => null,
            };
            if (
                HortoGest.Domain.Fps.FishingRules.WeatherAlert(
                    previous,
                    risk,
                    f.StatusView.Status,
                    EligibilityService.Utc(f.FisPlannedDepartureAt),
                    lead,
                    DateTime.UtcNow
                )
            )
            {
                alerts++;
                var red = risk.Equals("RED", StringComparison.OrdinalIgnoreCase);
                await Notifications.NotifyRolesAsync(
                    db,
                    [Roles.FleetManager, Roles.Master],
                    "WEATHER_ALERT",
                    red ? "CRITICAL" : "WARNING",
                    $"{f.FisCode} ({f.FisVsl.VslName}): risco {(red ? "vermelho" : "amarelo")}",
                    $"Previsão agravou-se para a janela {from:dd/MM HH:mm}–{to:dd/MM HH:mm} UTC (FPL-015).",
                    "FISHING",
                    key,
                    f.FisVslId,
                    ct
                );
                Outbox.Publish(
                    db,
                    "FPS",
                    "fps.weather.risk-raised.v1",
                    new { fisUid = f.FisUid, level = risk }
                );
                await SaveAsync(ct);
            }
        }
        if (refreshed > 0)
            await apis.ReportAsync("OPEN_METEO_MARINE", true, null, ct);
        return new
        {
            areas = refreshed,
            trips = trips.Count,
            alerts,
        };
    }
}
