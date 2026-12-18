/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Emd;

/// <summary>Indicadores do EMD (catálogo em emd.KPI_DEFINITION).</summary>
public static class Kpi
{
    public static double? Cpue(double catchKg, double daysAtSea) =>
        daysAtSea > 0 ? catchKg / daysAtSea : null;

    public static (long Margin, double? MarginPct) Margin(long revenueCents, long costsCents)
    {
        var m = revenueCents - costsCents;
        return (m, revenueCents > 0 ? (double)m / revenueCents : null);
    }

    public static double? Dso(long receivablesCents, long creditSalesCents, int periodDays) =>
        creditSalesCents > 0 ? (double)receivablesCents / creditSalesCents * periodDays : null;

    public static KpiState State(
        double value,
        bool higherIsBetter,
        double? warning,
        double? critical
    )
    {
        bool Worse(double limit) => higherIsBetter ? value < limit : value > limit;
        if (critical is { } c && Worse(c))
            return KpiState.Critical;
        if (warning is { } w && Worse(w))
            return KpiState.Warning;
        return KpiState.Ok;
    }
}
