/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Ownership;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fss.Services;

/// <summary>
/// UC-FSS-10 — reconciliação do lote com a pesca de origem (fss.LOT_RECONCILIATION, FSS-RF-014): desembarcado = vendido
/// + quinhão + barcos de apoio + outras saídas. Não altera o lote nem os documentos: a pesca reconciliada fica no facto.
/// </summary>
[UseCase("UC-FSS-10")]
[Owns(typeof(LotReconciliation))]
public sealed class LotReconciliationService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task<object> ReconcileAsync(
        Guid landing,
        Guid fishingUid,
        Guid? by,
        CancellationToken ct = default
    )
    {
        // pesca concluída da mesma embarcação e lote equilibrado: regras FSS-RF-014 e FSSR-014 (LotReconciliationRules)
        var l = await Db.Landing.AsNoTracking().FirstOrDefaultAsync(x => x.LndUid == landing, ct)
            ?? throw SalesDocumentService.Missing("Desembarque");
        if (await Db.LotReconciliation.AnyAsync(r => r.LrcLndUid == landing, ct))
            throw new DomainException([new("FSS-RF-014", "O lote já está reconciliado.")]);
        if (!await Db.Fishing.AnyAsync(x => x.FisUid == fishingUid, ct))
            throw SalesDocumentService.Missing("Pesca");
        var balance = await Db
            .VwLandingBalance.AsNoTracking()
            .Where(b => b.LndUid == landing)
            .ToListAsync(ct);
        var est = await Db
            .FishingTanksVolumes.AsNoTracking()
            .Where(t => t.FtvFisUid == fishingUid && !t.FtvIsDeleted)
            .SumAsync(t => (decimal?)t.FtvEstimatedWeightKg, ct);
        var landed = balance.Sum(b => b.LandedBoxes ?? 0);
        var accounted = balance.Sum(b =>
            (b.SoldBoxes ?? 0)
            + (b.CrewBoxes ?? 0)
            + (b.SupportBoatBoxes ?? 0)
            + (b.OtherBoxes ?? 0)
        );
        Db.LotReconciliation.Add(
            new LotReconciliation
            {
                LrcUid = Guid.CreateVersion7(),
                LrcLndUid = landing,
                LrcFisUid = fishingUid,
                LrcEstimatedKg = est,
                LrcLandedBoxes = landed,
                LrcAccountedBoxes = accounted,
                LrcDifferenceBoxes = landed - accounted,
                LrcReconciledAt = DateTime.UtcNow,
                LrcReconciledBy = by,
            }
        );
        var revenue = await Db
            .SalesDocument.AsNoTracking()
            .Where(d =>
                d.SdcLndUid == landing
                && d.StatusView!.DocStatus == "N"
                && (d.SdcDocType == "FT" || d.SdcDocType == "FR" || d.SdcDocType == "NC")
            )
            .SumAsync(d => (decimal?)(d.SdcDocType == "NC" ? -d.SdcNetTotal : d.SdcNetTotal), ct)
            ?? 0;
        var result = new
        {
            lndUid = landing,
            code = l.LndCode,
            fisUid = fishingUid,
            revenueNet = revenue,
            balance = balance.Select(b => new
            {
                prdId = b.PrdId,
                landed = b.LandedBoxes,
                sold = b.SoldBoxes,
                crew = b.CrewBoxes,
                supportBoats = b.SupportBoatBoxes,
                other = b.OtherBoxes,
            }),
        };
        Outbox.Publish(Db, "FSS", "fss.landing.reconciled.v1", result);
        await SaveAsync(ct);
        return result;
    }
}
