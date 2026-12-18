/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Emd;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Platform.Security;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Emd.Services;

/// <summary>
/// UC-EMD-06 — alertas dos indicadores fora da meta (emd.KPI_ALERT, tarefa emd.alerts): um alerta por meta, período e
/// nível; a Direção é notificada e marca-o como visto.
/// </summary>
[UseCase("UC-EMD-06")]
[Owns(typeof(KpiAlert))]
public sealed class KpiAlertService(HortoGestDbContext db, EmdQueries queries) : OwnerService(db)
{
    public async Task<int> EvaluateAsync(DateOnly today, CancellationToken ct = default)
    {
        var targets = await Db
            .KpiTarget.AsNoTracking()
            .Include(t => t.KptKpiCodeNavigation)
            .Where(t =>
                t.KptPeriodStart <= today
                && t.KptPeriodEnd >= today
                && t.KptKpiCodeNavigation.KpiIsActive
            )
            .ToListAsync(ct);
        var n = 0;
        foreach (var t in targets)
        {
            var value = await queries.ValueAsync(
                t.KptKpiCode,
                t.KptPeriodStart,
                today,
                t.KptVslId,
                ct
            );
            var level = EmdQueries.StateOf(t.KptKpiCodeNavigation, value, t);
            if (level is not ("WARNING" or "CRITICAL"))
                continue;
            if (
                await Db.KpiAlert.AnyAsync(
                    a =>
                        a.KalKptId == t.KptId
                        && a.KalPeriodStart == t.KptPeriodStart
                        && a.KalLevel == level,
                    ct
                )
            )
                continue;
            Db.KpiAlert.Add(
                new KpiAlert
                {
                    KalKpiCode = t.KptKpiCode,
                    KalKptId = t.KptId,
                    KalVslId = t.KptVslId,
                    KalPeriodStart = t.KptPeriodStart,
                    KalLevel = level,
                    KalValue = value!.Value,
                    KalRaisedAt = DateTime.UtcNow,
                }
            );
            await Notifications.NotifyRolesAsync(
                Db,
                [Roles.Management],
                "KPI_BREACH",
                level == "CRITICAL" ? "CRITICAL" : "WARNING",
                $"{t.KptKpiCodeNavigation.KpiName}: {(level == "CRITICAL" ? "nível crítico" : "aviso")}",
                $"Valor {value:N2} {t.KptKpiCodeNavigation.KpiUnitLabel} (meta {t.KptTargetValue:N2}).",
                "KPI_TARGET",
                t.KptId.ToString(),
                t.KptVslId,
                ct
            );
            n++;
        }
        await SaveAsync(ct);
        return n;
    }

    public async Task AcknowledgeAsync(int id, CancellationToken ct = default)
    {
        var a = await Db.KpiAlert.FindAsync([id], ct)
            ?? throw new NotFoundException("Alerta inexistente.");
        a.KalAcknowledgedAt ??= DateTime.UtcNow;
        await SaveAsync(ct);
    }
}
