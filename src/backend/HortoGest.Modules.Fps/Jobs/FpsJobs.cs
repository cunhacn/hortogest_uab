/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Modules.Fps.Services;
using HortoGest.Platform.Security;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Jobs;

/// <summary>Tarefas periódicas do FPS executadas pelo Worker (Quartz.NET).</summary>
public sealed class FpsJobs(
    HortoGestDbContext db,
    WeatherForecastService env,
    CancellationService cancellations
)
{
    /// <summary>FPL-005 (tarefa diária): cancela as pescas pendentes cujo dia chegou e avisa.</summary>
    public async Task<int> CancelOverduePendingAsync(CancellationToken ct)
    {
        var due = await cancellations.CancelOverduePendingAsync(DateTime.UtcNow, ct);
        var n = due.Count;
        foreach (var f in due)
        {
            await Notifications.NotifyRolesAsync(
                db,
                [Roles.FleetManager, Roles.Master],
                "FISHING_AUTO_CANCELLED",
                "WARNING",
                $"{f.FisCode} cancelada automaticamente",
                "A embarcação continuava indisponível no dia previsto (FPL-005).",
                "FISHING",
                f.FisUid.ToString(),
                f.FisVslId,
                ct
            );
        }
        await db.SaveChangesAsync(ct);
        return n;
    }

    /// <summary>FPS-RF-007/008: alertas diários de renovação de licenças e de manutenções devidas (uma notificação por dia e registo).</summary>
    public async Task<int> ExpiryAlertsAsync(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var since = DateTime.UtcNow.Date;
        var certs = await db
            .VesselCertificate.AsNoTracking()
            .Where(c =>
                c.VceIsActive
                && c.VceVsl.VslIsActive
                && c.VceValidTo <= today.AddDays(c.VceCet.CetRenewalLeadDays)
            )
            .Where(c =>
                !db.VesselCertificate.Any(n =>
                    n.VceVslId == c.VceVslId
                    && n.VceCetId == c.VceCetId
                    && n.VceIsActive
                    && n.VceValidTo > c.VceValidTo
                )
            )
            .Select(c => new
            {
                c.VceId,
                c.VceVslId,
                vessel = c.VceVsl.VslName,
                type = c.VceCet.CetNamePt,
                c.VceValidTo,
            })
            .ToListAsync(ct);
        var sent = 0;
        foreach (var c in certs)
        {
            var key = $"CERT-{c.VceId}";
            if (
                await db.Notification.AnyAsync(
                    n => n.NtfEntityKey == key && n.NtfSentAt >= since,
                    ct
                )
            )
                continue;
            var days = c.VceValidTo.DayNumber - today.DayNumber;
            await Notifications.NotifyRolesAsync(
                db,
                [Roles.FleetManager, Roles.Management],
                "LICENSE_EXPIRY",
                days <= 7 ? "CRITICAL" : "WARNING",
                $"{c.vessel}: {c.type} {(days < 0 ? "caducada" : $"expira em {days} dia(s)")}",
                $"Validade até {c.VceValidTo:dd/MM/yyyy}. Renove para evitar o bloqueio de pescas (FPL-006/007).",
                "VESSEL_CERTIFICATE",
                key,
                c.VceVslId,
                ct
            );
            sent++;
        }
        var maint = await db
            .VesselMaintenanceEvent.AsNoTracking()
            .Where(m =>
                m.VmeNextDueDate != null
                && m.VmeNextDueDate <= today.AddDays(14)
                && !m.VmeIsDeleted
                && m.VmeVseU.VseStatus == "DONE"
            )
            .Select(m => new
            {
                m.VmeId,
                m.VmeNextDueDate,
                vessel = m.VmeVseU.VseVsl.VslName,
                m.VmeVseU.VseVslId,
                m.VmeVseU.VseDescription,
            })
            .ToListAsync(ct);
        foreach (var m in maint)
        {
            var key = $"MAINT-{m.VmeId}";
            if (
                await db.Notification.AnyAsync(
                    n => n.NtfEntityKey == key && n.NtfSentAt >= since,
                    ct
                )
            )
                continue;
            await Notifications.NotifyRolesAsync(
                db,
                [Roles.FleetManager],
                "MAINTENANCE_DUE",
                "WARNING",
                $"{m.vessel}: manutenção devida",
                $"\"{m.VseDescription}\" — próxima prevista para {m.VmeNextDueDate:dd/MM/yyyy} (FPL-010).",
                "VESSEL_MAINTENANCE_EVENT",
                key,
                m.VseVslId,
                ct
            );
            sent++;
        }
        await db.SaveChangesAsync(ct);
        return sent;
    }

    public Task<object> WeatherAsync(CancellationToken ct) => env.RunAsync(ct);
}
