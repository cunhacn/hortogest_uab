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
using HortoGest.Infrastructure.Rules;
using HortoGest.Modules.Fps.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Services;

/// <summary>
/// UC-FPS-11 — finalizar a pesca (ADR-FPS-06): regresso, porto, gasóleo restante, milhas e horas de motor
/// (fps.FISHING_COMPLETION), estimativa dos porões (FPL-020) e alocações da produção a bordo. Publica
/// fps.fishing.completed.v1 (ADR-FPS-05): o FSS abre o lote e o EMS sugere as despesas.
/// </summary>
[UseCase("UC-FPS-11")]
[Owns(typeof(FishingCompletion))]
[Owns(typeof(FishingTanksVolumes))]
[Owns(typeof(FishingProductionAllocations))]
public sealed class CompletionService(HortoGestDbContext db, SystemParameters par)
    : OwnerService(db)
{
    public async Task<FishingCompletion> CompleteAsync(
        Guid uid,
        CompleteInput i,
        CancellationToken ct = default
    )
    {
        var f = await Db.Fishing.FindAsync([uid], ct)
            ?? throw new NotFoundException("Pesca inexistente.");
        var returnAt = i.ReturnAt?.ToUniversalTime() ?? DateTime.UtcNow;
        var boxKg = await par.DecimalAsync("FPS_BOX_NOMINAL_KG", 25m, ct);
        var tanks = await Db
            .VesselTanksDetails.AsNoTracking()
            .Where(t => t.VtdVslId == f.FisVslId)
            .ToDictionaryAsync(t => t.VtdId, ct);
        await using var tx = Db.Database.CurrentTransaction is null
            ? await Db.Database.BeginTransactionAsync(ct)
            : null;
        foreach (var t in i.Tanks)
        {
            if (!tanks.TryGetValue(t.TankId, out var tank))
                throw new NotFoundException($"Tanque {t.TankId} da embarcação inexistente.");
            var (vol, kg, boxes) = FishingRules.Tank(
                tank.VtdVolumeM3,
                t.FillPercent,
                tank.VtdKgPerM3 ?? 0,
                boxKg
            );
            var existing = await Db.FishingTanksVolumes.FirstOrDefaultAsync(
                x => x.FtvFisUid == uid && x.FtvVtdId == t.TankId && x.FtvFshId == t.FishId,
                ct
            );
            var row = existing
                ?? Db.FishingTanksVolumes.Add(
                    new FishingTanksVolumes
                    {
                        FtvUid = Guid.CreateVersion7(),
                        FtvFisUid = uid,
                        FtvVtdId = t.TankId,
                        FtvFshId = t.FishId,
                    }
                ).Entity;
            row.FtvFillPercent = t.FillPercent;
            row.FtvEstimatedVolumeM3 = vol;
            row.FtvEstimatedWeightKg = kg;
            row.FtvEstimatedBoxes = boxes;
            row.FtvRecordedAt = returnAt;
            row.FtvIsDeleted = false;
        }
        foreach (var a in i.Allocations ?? [])
            Db.FishingProductionAllocations.Add(
                new FishingProductionAllocations
                {
                    FpaUid = Guid.CreateVersion7(),
                    FpaFisUid = uid,
                    FpaAllocationType = a.AllocationType,
                    FpaFsbUid = a.SupportBoatUid,
                    FpaEmpId = a.EmployeeId,
                    FpaFshId = a.FishId,
                    FpaBoxes = a.Boxes,
                    FpaRemarks = a.Remarks,
                }
            );
        var c = await RecordAsync(
            f,
            returnAt,
            i.LandingPortId,
            i.FuelLitres,
            i.EngineHours,
            i.LogNm,
            i.Remarks,
            null,
            ct
        );
        if (tx is not null)
            await tx.CommitAsync(ct);
        return c;
    }

    /// <summary>Regista o fim (FPL-014 nas regras da gravação) e publica o evento de integração.</summary>
    public async Task<FishingCompletion> RecordAsync(
        Fishing f,
        DateTime returnAt,
        int landingPortId,
        decimal? fuelLeft,
        decimal? engineHours,
        decimal? miles,
        string? remarks,
        Guid? completionUid,
        CancellationToken ct = default
    )
    {
        var c = new FishingCompletion
        {
            FcmUid = completionUid ?? Guid.CreateVersion7(),
            FcmFisUid = f.FisUid,
            FcmActualReturnAt = returnAt,
            FcmLandingPorId = landingPortId,
            FcmFuelLeftL = fuelLeft,
            FcmEngineHours = engineHours,
            FcmMilesNm = miles,
            FcmRemarks = remarks,
        };
        Db.FishingCompletion.Add(c);
        await PublishCompletedAsync(f, c, ct);
        await SaveAsync(ct);
        return c;
    }

    private async Task PublishCompletedAsync(Fishing f, FishingCompletion c, CancellationToken ct)
    {
        var tanks = await Db.ProjectedAsync(
            Db.FishingTanksVolumes.Where(t => t.FtvFisUid == f.FisUid && !t.FtvIsDeleted),
            t => t.FtvFisUid == f.FisUid && !t.FtvIsDeleted,
            ct
        );
        var catch_ = tanks
            .GroupBy(t => t.FtvFshId)
            .Select(g => new
            {
                fishId = g.Key,
                kg = g.Sum(x => x.FtvEstimatedWeightKg),
                boxes = g.Sum(x => x.FtvEstimatedBoxes),
            })
            .ToList();
        var departure = await Db
            .FishingDeparture.AsNoTracking()
            .Where(d => d.FdpFisUid == f.FisUid)
            .Select(d => (DateTime?)d.FdpActualDepartureAt)
            .FirstOrDefaultAsync(ct);
        Outbox.Publish(
            Db,
            "FPS",
            "fps.fishing.completed.v1",
            new
            {
                fisUid = f.FisUid,
                code = f.FisCode,
                vesselId = f.FisVslId,
                departure,
                @return = c.FcmActualReturnAt,
                estimatedCatch = catch_,
            }
        );
    }
}
