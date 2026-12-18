/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Platform.Security;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Services;

/// <summary>
/// UC-FPS-04 — eventos, manutenções e estado operacional da embarcação (fps.VESSEL_EVENTS, manutenções e
/// fps.VESSEL_STATUS_CHANGE). O estado da embarcação é o da última mudança (vw_vessel_status, ADR-053); as pescas
/// planeadas ficam pendentes ou voltam a planeadas sem serem alteradas (FPL-005 derivado).
/// </summary>
[UseCase("UC-FPS-04")]
[Owns(typeof(VesselEvents))]
[Owns(typeof(VesselMaintenanceEvent))]
[Owns(typeof(VesselMaintenanceEventDetails))]
[Owns(typeof(VesselStatusChange))]
public sealed class VesselEventService(HortoGestDbContext db) : OwnerService(db)
{
    /// <summary>Muda o estado da embarcação e avisa das pescas que passaram a pendentes ou voltaram a planeadas.</summary>
    public async Task<object> ChangeStatusAsync(
        Vessel v,
        int toStatus,
        string? reason,
        Guid? eventUid,
        CancellationToken ct = default
    )
    {
        var to = await Db.VesselStatus.FindAsync([toStatus], ct)
            ?? throw new HortoGest.Domain.Shared.NotFoundException("Estado inexistente.");
        var from = await FishingFacts.VesselStatusAsync(Db, v.VslId, ct);
        var before = await Db
            .Fishing.AsNoTracking()
            .Where(f => f.FisVslId == v.VslId)
            .Select(f => new
            {
                f.FisUid,
                f.FisCode,
                Status = f.StatusView!.Status,
            })
            .ToListAsync(ct);
        Db.VesselStatusChange.Add(
            new VesselStatusChange
            {
                VscVslId = v.VslId,
                VscFromVssId = from?.VssId,
                VscToVssId = to.VssId,
                VscChangedAt = DateTime.UtcNow,
                VscVseUid = eventUid,
                VscReason = reason ?? Db.Changes.Reason,
            }
        );
        if (from is not null)
            Outbox.Publish(
                Db,
                "FPS",
                "fps.vessel.status-changed.v1",
                new
                {
                    vesselId = v.VslId,
                    to = to.VssCode,
                    eventUid,
                }
            );
        await SaveAsync(ct);
        var after = await Db
            .Fishing.AsNoTracking()
            .Where(f => f.FisVslId == v.VslId)
            .Select(f => new
            {
                f.FisUid,
                f.FisCode,
                Status = f.StatusView!.Status,
            })
            .ToListAsync(ct);
        var changed = after
            .Where(a => before.Any(b => b.FisUid == a.FisUid && b.Status != a.Status))
            .Select(a => new
            {
                a.FisUid,
                a.FisCode,
                FisStatus = a.Status,
            })
            .ToList();
        if (changed.Count > 0)
        {
            await Notifications.NotifyRolesAsync(
                Db,
                [Roles.FleetManager, Roles.Master],
                "FISHING_PENDING",
                "WARNING",
                $"{v.VslName}: {to.VssNamePt}",
                $"{changed.Count} pesca(s) passaram a {(to.VssAllowsFishing ? "planeadas" : "pendentes")} (FPL-005): {string.Join(", ", changed.Select(c => c.FisCode))}.",
                "VESSEL",
                v.VslId.ToString(),
                v.VslId
            );
            await SaveAsync(ct);
        }
        return new
        {
            statusId = to.VssId,
            status = to.VssNamePt,
            affectedFishing = changed,
        };
    }

    /// <summary>FPL-019: estado em que um evento iniciado de um tipo com estado implícito (avaria, manutenção) põe a embarcação.</summary>
    public async Task<object?> ApplyEventStatusAsync(VesselEvents e, CancellationToken ct = default)
    {
        var v = e.VseVsl
            ?? await Db.Vessel.FindAsync([e.VseVslId], ct)
            ?? throw new HortoGest.Domain.Shared.NotFoundException("Embarcação inexistente.");
        var current = await FishingFacts.VesselStatusAsync(Db, v.VslId, ct);
        return
            await FpsChecks.EventVesselStatusAsync(
                Db,
                e.VseVetId,
                e.VseStatus,
                current?.VssId ?? 0,
                ct
            )
                is { } vss
            ? await ChangeStatusAsync(v, vss, $"Evento: {e.VseDescription}", e.VseUid, ct)
            : null;
    }

    public async Task<VesselEvents> RecordAsync(
        VesselEvents e,
        VesselMaintenanceEvent? maintenance,
        CancellationToken ct = default
    )
    {
        Db.VesselEvents.Add(e);
        if (maintenance is not null)
            Db.VesselMaintenanceEvent.Add(maintenance);
        Outbox.Publish(
            Db,
            "FPS",
            "fps.vessel.event-recorded.v1",
            new
            {
                eventUid = e.VseUid,
                vesselId = e.VseVslId,
                cost = e.VseCostImpact,
                currency = e.VseCurCode,
                costClass = e.VseCostClass,
            }
        );
        await SaveAsync(ct);
        return e;
    }

    public async Task CompleteAsync(VesselEvents e, CancellationToken ct = default)
    {
        Outbox.Publish(
            Db,
            "FPS",
            "fps.vessel.event-completed.v1",
            new
            {
                eventUid = e.VseUid,
                vesselId = e.VseVslId,
                cost = e.VseCostImpact,
                currency = e.VseCurCode,
                costClass = e.VseCostClass,
            }
        );
        await SaveAsync(ct);
    }

    /// <summary>Histórico de estados de uma embarcação que vai ser eliminada (sem pescas nem eventos).</summary>
    public async Task DeleteHistoryAsync(int vesselId, CancellationToken ct = default)
    {
        Db.VesselStatusChange.RemoveRange(
            await Db.VesselStatusChange.Where(c => c.VscVslId == vesselId).ToListAsync(ct)
        );
        await SaveAsync(ct);
    }
}
