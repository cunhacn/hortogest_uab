/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Fps;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Ownership;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Services;

/// <summary>
/// UC-FPS-12 — cancelar a pesca (fps.FISHING_CANCELLATION, ADR-FPS-06): pelo gestor, com motivo, ou pelo agendador
/// quando a pesca continua pendente no dia previsto (FPL-005). Publica fps.fishing.cancelled.v1.
/// </summary>
[UseCase("UC-FPS-12")]
[Owns(typeof(FishingCancellation))]
public sealed class CancellationService(HortoGestDbContext db) : OwnerService(db)
{
    public const string Manual = "MANUAL",
        Scheduler = "SCHEDULER";

    public async Task<FishingCancellation> CancelAsync(
        Guid uid,
        string reasonCode,
        string? reasonText,
        string source = Manual,
        CancellationToken ct = default
    )
    {
        if (await Db.Fishing.FindAsync([uid], ct) is null)
            throw new NotFoundException("Pesca inexistente.");
        var c = new FishingCancellation
        {
            FcnUid = Guid.CreateVersion7(),
            FcnFisUid = uid,
            FcnReasonCode = reasonCode,
            FcnReasonText = reasonText,
            FcnSource = source,
            FcnCancelledAt = DateTime.UtcNow,
        };
        Db.FishingCancellation.Add(c);
        Outbox.Publish(Db, "FPS", "fps.fishing.cancelled.v1", new { fisUid = uid, reasonCode });
        await SaveAsync(ct);
        return c;
    }

    /// <summary>FPL-005 (tarefa fps.cancel-overdue): as pescas ainda pendentes no dia previsto são canceladas.</summary>
    public async Task<IReadOnlyList<Fishing>> CancelOverduePendingAsync(
        DateTime now,
        CancellationToken ct = default
    )
    {
        var end = DateOnly
            .FromDateTime(now)
            .AddDays(1)
            .ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var due = await Db
            .Fishing.Where(f =>
                f.StatusView!.Status == FishingRules.Pending && f.FisPlannedDepartureAt < end
            )
            .ToListAsync(ct);
        using (Db.Changes.AsRule("FPL-005"))
            foreach (var f in due)
                await CancelAsync(
                    f.FisUid,
                    "OVERDUE",
                    "Cancelada automaticamente: embarcação ainda indisponível no dia previsto (FPL-005).",
                    Scheduler,
                    ct
                );
        return due;
    }
}
