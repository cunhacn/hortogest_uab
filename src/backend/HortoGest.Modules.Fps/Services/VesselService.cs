/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Ownership;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Services;

/// <summary>
/// UC-FPS-01 — embarcações e ciclo de vida (fps.VESSEL, porões, equipamentos e histórico do ciclo de vida). O estado
/// operacional é um facto do <see cref="VesselEventService"/> (UC-FPS-04); este serviço pede-lhe o estado inicial.
/// </summary>
[UseCase("UC-FPS-01")]
[Owns(typeof(Vessel))]
[Owns(typeof(VesselTanksDetails))]
[Owns(typeof(VesselEquipment))]
[Owns(typeof(VesselLifecycleChange))]
public sealed class VesselService(HortoGestDbContext db, VesselEventService events)
    : OwnerService(db)
{
    /// <summary>Cria a embarcação na fase indicada (ou OPERATION) e regista o estado inicial dessa fase.</summary>
    public async Task<Vessel> CreateAsync(
        Vessel v,
        int? lifecycleId,
        int? statusId,
        CancellationToken ct = default
    )
    {
        v.VslVlcId = lifecycleId
            ?? await Db
                .VesselLifecycle.Where(l => l.VlcCode == "OPERATION")
                .Select(l => l.VlcId)
                .FirstAsync(ct);
        var status = statusId
            ?? await Db
                .VesselStatus.Where(s => s.VssVlcId == v.VslVlcId)
                .OrderBy(s => s.VssId)
                .Select(s => s.VssId)
                .FirstAsync(ct);
        await using var tx = Db.Database.CurrentTransaction is null
            ? await Db.Database.BeginTransactionAsync(ct)
            : null;
        Db.Vessel.Add(v);
        await SaveAsync(ct);
        Outbox.Publish(
            Db,
            "FPS",
            "fps.vessel.created.v1",
            new { vesselId = v.VslId, name = v.VslName }
        ); // o EMS cria o centro de custo (EMS-RF-005)
        await events.ChangeStatusAsync(v, status, "Estado inicial", null, ct);
        if (tx is not null)
            await tx.CommitAsync(ct);
        return v;
    }

    /// <summary>Muda de fase do ciclo de vida (FPL-016 nas regras) e põe a embarcação no primeiro estado da nova fase.</summary>
    public async Task<int?> ChangeLifecycleAsync(
        Vessel v,
        int lifecycleId,
        string? reason,
        CancellationToken ct = default
    )
    {
        var firstStatus = await Db
            .VesselStatus.Where(s => s.VssVlcId == lifecycleId)
            .OrderBy(s => s.VssId)
            .Select(s => (int?)s.VssId)
            .FirstOrDefaultAsync(ct);
        await using var tx = Db.Database.CurrentTransaction is null
            ? await Db.Database.BeginTransactionAsync(ct)
            : null;
        Db.Changes.Reason = reason;
        v.VslVlcId = lifecycleId;
        await SaveAsync(ct);
        if (firstStatus is { } s)
            await events.ChangeStatusAsync(v, s, reason, null, ct);
        if (tx is not null)
            await tx.CommitAsync(ct);
        return firstStatus;
    }

    /// <summary>FPS-RF-001.c: eliminar só sem pescas nem vendas; caso contrário inativar para auditoria.</summary>
    public async Task<bool> DeleteOrDeactivateAsync(Vessel v, CancellationToken ct = default)
    {
        var id = v.VslId;
        var used =
            await Db.Fishing.AnyAsync(f => f.FisVslId == id, ct)
            || await Db.Landing.AnyAsync(l => l.LndVslId == id, ct)
            || await Db.SalesDocument.AnyAsync(
                s => s.SdcFisU != null && s.SdcFisU.FisVslId == id,
                ct
            )
            || await Db.VesselCertificate.AnyAsync(c => c.VceVslId == id, ct)
            || await Db.VesselEvents.AnyAsync(e => e.VseVslId == id, ct)
            || await Db.VesselStatusChange.AnyAsync(
                c => c.VscVslId == id && c.VscFromVssId != null,
                ct
            );
        if (used)
        {
            v.VslIsActive = false;
            await SaveAsync(ct);
            return false;
        }
        await using var tx = await Db.Database.BeginTransactionAsync(ct);
        await events.DeleteHistoryAsync(id, ct);
        Db.VesselTanksDetails.RemoveRange(
            await Db.VesselTanksDetails.Where(t => t.VtdVslId == id).ToListAsync(ct)
        );
        Db.VesselEquipment.RemoveRange(
            await Db.VesselEquipment.Where(t => t.VeqVslId == id).ToListAsync(ct)
        );
        Db.VesselLifecycleChange.RemoveRange(
            await Db.VesselLifecycleChange.Where(t => t.VlccVslId == id).ToListAsync(ct)
        );
        Db.Vessel.Remove(v);
        await SaveAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }
}
