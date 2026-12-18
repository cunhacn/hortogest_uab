/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Modules.Fss.Agt;
using HortoGest.Platform.Security;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fss.Jobs;

/// <summary>Tarefas periódicas do FSS (Worker): comunicação AGT, bloqueio por dívida vencida (FSSR-003), lotes por reconciliar (FSSR-010).</summary>
public sealed class FssJobs(HortoGestDbContext db, AgtService agt, SystemParameters par)
{
    public Task<object> AgtAsync(CancellationToken ct) => agt.RunAsync(ct);

    /// <summary>FSSR-003: avisa dos compradores bloqueados por faturas vencidas (o bloqueio é calculado: vw_buyer_credit_status).</summary>
    public async Task<int> BlockOverdueBuyersAsync(CancellationToken ct)
    {
        var days = await par.IntAsync("FSS_CREDIT_BLOCK_OVERDUE_DAYS", 15, ct);
        var n = await db.VwBuyerCreditStatus.CountAsync(b => b.MaxDaysOverdue > days, ct);
        var since = DateTime.UtcNow.Date;
        if (
            n > 0
            && !await db.Notification.AnyAsync(
                x =>
                    x.NtfEntityKey == "overdue"
                    && x.NtfNotificationType == "CREDIT_OVERDUE"
                    && x.NtfSentAt >= since,
                ct
            )
        )
        {
            await Notifications.NotifyRolesAsync(
                db,
                [Roles.Finance, Roles.SalesOperator],
                "CREDIT_OVERDUE",
                "WARNING",
                $"{n} comprador(es) bloqueado(s) para crédito",
                $"Faturas vencidas há mais de {days} dias (FSSR-003).",
                "BUYER",
                "overdue",
                null,
                ct
            );
            await db.SaveChangesAsync(ct);
        }
        return n;
    }

    public async Task<int> ReconcileRemindersAsync(CancellationToken ct)
    {
        var days = await par.IntAsync("FSS_RECONCILE_MAX_DAYS", 3, ct);
        var limit = DateTime.UtcNow.AddDays(-days);
        var since = DateTime.UtcNow.Date;
        var lots = await db
            .Landing.AsNoTracking()
            .Where(l =>
                l.StatusView!.Status != "RECONCILED" && !l.LndIsDeleted && l.LndLandedAt < limit
            )
            .Select(l => new { l.LndUid, l.LndCode })
            .ToListAsync(ct);
        var sent = 0;
        foreach (var l in lots)
        {
            var key = $"RECON-{l.LndUid}";
            if (
                await db.Notification.AnyAsync(
                    n => n.NtfEntityKey == key && n.NtfSentAt >= since,
                    ct
                )
            )
                continue;
            await Notifications.NotifyRolesAsync(
                db,
                [Roles.Finance],
                "SYSTEM",
                "WARNING",
                $"Lote {l.LndCode} por reconciliar",
                $"Passaram mais de {days} dias desde o desembarque (FSSR-010).",
                "LANDING",
                key,
                null,
                ct
            );
            sent++;
        }
        await db.SaveChangesAsync(ct);
        return sent;
    }
}
