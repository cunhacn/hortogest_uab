/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Emd;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Emd;
using HortoGest.Modules.Emd.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Emd.Services;

/// <summary>
/// UC-EMD-01/02/03/07 — consultas só de leitura (ADR-EMD-05): o valor de cada indicador do catálogo num período, calculado
/// sobre as vistas dos outros subsistemas (vw_trip_economics, mv_daily_sales, vw_receivables_aging, vw_fleet_status,
/// vw_crew_activity, vw_fishing_status). O EMD não escreve fora das suas classes.
/// </summary>
public sealed class EmdQueries(HortoGestDbContext db)
{
    /// <summary>Indicadores calculados por esta versão (os restantes do catálogo ficam sem valor).</summary>
    public static readonly string[] Supported =
    [
        "REVENUE_NET",
        "AVG_PRICE_KG",
        "TRIP_MARGIN",
        "TRIP_MARGIN_PCT",
        "CPUE_KG_DAY",
        "DAYS_AT_SEA",
        "COST_PER_KG",
        "FUEL_L_PER_T",
        "DSO",
        "OVERDUE_RATIO",
        "FLEET_AVAILABILITY",
        "MAINT_COMPLIANCE",
        "CREW_DAYS",
        "TRIP_CANCEL_RATE",
    ];

    /// <summary>Valor do indicador entre as datas (inclusive), opcionalmente de uma embarcação.</summary>
    public async Task<decimal?> ValueAsync(
        string code,
        DateOnly from,
        DateOnly to,
        int? vessel = null,
        CancellationToken ct = default
    )
    {
        var trips = db
            .VwTripEconomics.AsNoTracking()
            .Where(t =>
                t.TripDate >= from && t.TripDate <= to && (vessel == null || t.FisVslId == vessel)
            );
        switch (code)
        {
            case "REVENUE_NET":
                return vessel is null
                    ? await db
                        .MvDailySales.AsNoTracking()
                        .Where(s => s.SaleDate >= from && s.SaleDate <= to)
                        .SumAsync(s => s.NetAmount, ct)
                        ?? 0
                    : await trips.SumAsync(t => t.RevenueNet, ct) ?? 0;
            case "AVG_PRICE_KG":
            {
                var sales = await db
                    .MvDailySales.AsNoTracking()
                    .Where(s => s.SaleDate >= from && s.SaleDate <= to)
                    .Join(
                        db.Product,
                        s => s.PrdId,
                        p => p.PrdId,
                        (s, p) =>
                            new
                            {
                                s.NetAmount,
                                s.Quantity,
                                p.PrdUomCode,
                                p.PrdNominalWeightKg,
                            }
                    )
                    .ToListAsync(ct);
                var kg = sales.Sum(s =>
                    s.PrdUomCode == "KGM"
                        ? s.Quantity ?? 0
                        : (s.Quantity ?? 0) * (s.PrdNominalWeightKg ?? 0)
                );
                return kg > 0 ? Math.Round(sales.Sum(s => s.NetAmount ?? 0) / kg, 2) : null;
            }
            case "TRIP_MARGIN":
                return await trips.SumAsync(t => t.Margin, ct) ?? 0;
            case "TRIP_MARGIN_PCT":
            {
                var r = await trips.SumAsync(t => t.RevenueNet, ct) ?? 0;
                return r > 0
                    ? Math.Round((await trips.SumAsync(t => t.Margin, ct) ?? 0) / r * 100, 2)
                    : null;
            }
            case "CPUE_KG_DAY":
                return Ratio(
                    await trips.SumAsync(t => t.EstCatchKg, ct),
                    await trips.SumAsync(t => t.DaysAtSea, ct)
                );
            case "DAYS_AT_SEA":
                return Math.Round(await trips.SumAsync(t => t.DaysAtSea, ct) ?? 0, 2);
            case "COST_PER_KG":
                return Ratio(
                    await trips.SumAsync(t => t.DirectCosts, ct),
                    await trips.SumAsync(t => t.EstCatchKg, ct)
                );
            case "FUEL_L_PER_T":
                return Ratio(
                    await trips.SumAsync(t => t.FuelLitres, ct),
                    (await trips.SumAsync(t => t.EstCatchKg, ct)) / 1000m
                );
            case "DSO":
            {
                var open = await db.VwReceivablesAging.AsNoTracking().SumAsync(a => a.TotalOpen, ct)
                    ?? 0;
                var credit = await db
                    .MvDailySales.AsNoTracking()
                    .Where(s => s.SaleDate >= from && s.SaleDate <= to)
                    .SumAsync(s => s.CreditNetAmount, ct)
                    ?? 0;
                return
                    Kpi.Dso(Cents(open), Cents(credit), to.DayNumber - from.DayNumber + 1) is { } d
                    ? Math.Round((decimal)d, 1)
                    : null;
            }
            case "OVERDUE_RATIO":
            {
                var open = await db.VwReceivablesAging.AsNoTracking().SumAsync(a => a.TotalOpen, ct)
                    ?? 0;
                var notDue = await db.VwReceivablesAging.AsNoTracking().SumAsync(a => a.NotDue, ct)
                    ?? 0;
                return open > 0 ? Math.Round((open - notDue) / open * 100, 2) : 0;
            }
            case "FLEET_AVAILABILITY":
            {
                var fleet = await db
                    .VwFleetStatus.AsNoTracking()
                    .Where(v => vessel == null || v.VslId == vessel)
                    .ToListAsync(ct);
                return fleet.Count > 0
                    ? Math.Round(
                        100m * fleet.Count(v => v.VssAllowsFishing == true) / fleet.Count,
                        2
                    )
                    : null;
            }
            case "MAINT_COMPLIANCE":
            {
                var fleet = await db
                    .VwFleetStatus.AsNoTracking()
                    .Where(v => vessel == null || v.VslId == vessel)
                    .ToListAsync(ct);
                return fleet.Count > 0
                    ? Math.Round(
                        100m
                            * fleet.Count(v =>
                                v.NextMaintenanceDue is null || v.NextMaintenanceDue >= to
                            )
                            / fleet.Count,
                        2
                    )
                    : null;
            }
            case "CREW_DAYS":
            {
                var start = new DateOnly(from.Year, from.Month, 1);
                return await db
                    .VwCrewActivity.AsNoTracking()
                    .Where(c => c.Month >= start && c.Month <= to)
                    .SumAsync(c => c.DaysAtSea, ct)
                    ?? 0;
            }
            case "TRIP_CANCEL_RATE":
            {
                var start = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                var planned = db
                    .Fishing.AsNoTracking()
                    .Where(f =>
                        f.FisPlannedDepartureAt >= start
                        && f.FisPlannedDepartureAt < end
                        && (vessel == null || f.FisVslId == vessel)
                    );
                var total = await planned.CountAsync(ct);
                return total > 0
                    ? Math.Round(
                        100m
                            * await planned.CountAsync(f => f.StatusView!.Status == "CANCELLED", ct)
                            / total,
                        2
                    )
                    : null;
            }
            default:
                return null;
        }
    }

    private static decimal? Ratio(decimal? a, decimal? b) =>
        a is { } x && b is > 0 ? Math.Round(x / b.Value, 2) : null;

    private static long Cents(decimal kz) =>
        (long)Math.Round(kz * 100m, MidpointRounding.AwayFromZero);

    /// <summary>Meta em vigor numa data (a da embarcação prevalece sobre a global).</summary>
    public Task<KpiTarget?> TargetAsync(
        string code,
        DateOnly at,
        int? vessel,
        CancellationToken ct = default
    ) =>
        db
            .KpiTarget.AsNoTracking()
            .Where(t =>
                t.KptKpiCode == code
                && t.KptPeriodStart <= at
                && t.KptPeriodEnd >= at
                && (t.KptVslId == vessel || t.KptVslId == null)
            )
            .OrderByDescending(t => t.KptVslId != null)
            .ThenByDescending(t => t.KptPeriodStart)
            .FirstOrDefaultAsync(ct);

    /// <summary>Estado do valor face à meta (EMD-RF: sentido UP/DOWN do indicador; TARGET é tratado como UP).</summary>
    public static string? StateOf(KpiDefinition k, decimal? value, KpiTarget? t)
    {
        if (value is null || t is null)
            return null;
        var state = Kpi.State(
            (double)value.Value,
            k.KpiDirection != "DOWN",
            (double?)t.KptWarningValue,
            (double?)t.KptCriticalValue
        );
        return state switch
        {
            KpiState.Critical => "CRITICAL",
            KpiState.Warning => "WARNING",
            _ => "OK",
        };
    }

    /// <summary>UC-EMD-01: painel com os indicadores ativos no período (por omissão, os últimos 30 dias).</summary>
    public async Task<IReadOnlyList<KpiValue>> DashboardAsync(
        DateOnly from,
        DateOnly to,
        int? vessel,
        CancellationToken ct = default
    )
    {
        var list = new List<KpiValue>();
        foreach (
            var k in await db
                .KpiDefinition.AsNoTracking()
                .Where(k => k.KpiIsActive)
                .OrderBy(k => k.KpiPerspective)
                .ThenBy(k => k.KpiCode)
                .ToListAsync(ct)
        )
        {
            var v = await ValueAsync(k.KpiCode, from, to, vessel, ct);
            var t = await TargetAsync(k.KpiCode, to, vessel, ct);
            list.Add(
                new(
                    k.KpiCode,
                    k.KpiName,
                    k.KpiUnitLabel,
                    k.KpiDirection,
                    v,
                    t?.KptTargetValue,
                    StateOf(k, v, t)
                )
            );
        }
        return list;
    }

    /// <summary>UC-EMD-02: série histórica do indicador (instantâneos diários do recálculo).</summary>
    public async Task<object> SeriesAsync(
        string code,
        DateOnly from,
        DateOnly to,
        int? vessel,
        CancellationToken ct = default
    ) =>
        await db
            .KpiSnapshot.AsNoTracking()
            .Where(s =>
                s.KpsKpiCode == code
                && s.KpsSnapshotDate >= from
                && s.KpsSnapshotDate <= to
                && s.KpsVslId == vessel
                && s.KpsFshId == null
            )
            .OrderBy(s => s.KpsSnapshotDate)
            .Select(s => new { date = s.KpsSnapshotDate, value = s.KpsValue })
            .ToListAsync(ct);

    /// <summary>UC-EMD-03: comparação do indicador entre embarcações no período.</summary>
    public async Task<object> CompareAsync(
        string code,
        DateOnly from,
        DateOnly to,
        CancellationToken ct = default
    )
    {
        var rows = new List<object>();
        foreach (
            var v in await db
                .Vessel.AsNoTracking()
                .OrderBy(v => v.VslName)
                .Select(v => new { v.VslId, v.VslName })
                .ToListAsync(ct)
        )
            rows.Add(
                new
                {
                    vesselId = v.VslId,
                    vessel = v.VslName,
                    value = await ValueAsync(code, from, to, v.VslId, ct),
                }
            );
        return rows;
    }
}
