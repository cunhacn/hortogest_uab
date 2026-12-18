/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Modules.Emd.Services;

namespace HortoGest.Modules.Emd.Jobs;

/// <summary>Tarefas do EMD no Worker: emd.recalc (instantâneos do dia anterior e do próprio dia) e emd.alerts.</summary>
public sealed class EmdJobs(KpiSnapshotService snapshots, KpiAlertService alerts)
{
    private static DateOnly Today() => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(1)); // Luanda (UTC+1)

    public async Task<object> RecalcAsync(CancellationToken ct) =>
        new
        {
            yesterday = await snapshots.RecalcAsync(Today().AddDays(-1), ct),
            today = await snapshots.RecalcAsync(Today(), ct),
        };

    public async Task<object> AlertsAsync(CancellationToken ct) =>
        new { raised = await alerts.EvaluateAsync(Today(), ct) };
}
