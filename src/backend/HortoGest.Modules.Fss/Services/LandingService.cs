/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Fss.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fss.Services;

/// <summary>
/// UC-FSS-03 — desembarques (fss.LANDING e fss.LANDING_ITEM; FSS-RF-008): lote registado na doca ou aberto a partir do fim
/// da pesca (fps.fishing.completed.v1). O fecho (UC-FSS-15) e a reconciliação (UC-FSS-10) são de outros serviços (ADR-FSS-02).
/// </summary>
[UseCase("UC-FSS-03")]
[Owns(typeof(Landing))]
[Owns(typeof(LandingItem))]
public sealed class LandingService(HortoGestDbContext context) : OwnerService(context)
{
    private HortoGestDbContext db => Db;

    public async Task<object> CreateAsync(LandingInput i, CancellationToken ct = default)
    {
        int? vessel = i.VesselId;
        if (i.FishingUid is { } f)
        {
            var fis = await db.Fishing.AsNoTracking().FirstOrDefaultAsync(x => x.FisUid == f, ct)
                ?? throw SalesDocumentService.Missing("Pesca");
            vessel ??= fis.FisVslId;
        }
        // produto repetido e quantidades: regra FSS-RF-008 (LandingItemRules)
        var l = new Landing
        {
            LndUid = Guid.CreateVersion7(),
            LndCode = await NextCodeAsync(i.LandedAt, ct),
            LndFisUid = i.FishingUid,
            LndVslId = vessel,
            LndPorId = i.PortId,
            LndLandedAt = i.LandedAt.ToUniversalTime(),
            LndRemarks = i.Remarks,
        };
        db.Landing.Add(l);
        foreach (var it in i.Items)
            db.LandingItem.Add(
                new LandingItem
                {
                    LniUid = Guid.CreateVersion7(),
                    LniLndUid = l.LndUid,
                    LniPrdId = it.ProductId,
                    LniBoxes = it.Boxes,
                    LniWeightKg = it.WeightKg,
                    LniFreshnessGrade = it.Grade,
                }
            );
        await SaveAsync(ct);
        return new { uid = l.LndUid, code = l.LndCode };
    }

    public async Task<string> NextCodeAsync(DateTime at, CancellationToken ct)
    {
        var prefix = $"D-{at.ToUniversalTime().Year}-";
        var codes = await db
            .Landing.Where(x => x.LndCode.StartsWith(prefix))
            .Select(x => x.LndCode)
            .ToListAsync(ct);
        var max = codes
            .Select(c => int.TryParse(c[prefix.Length..], out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();
        return $"{prefix}{max + 1:D4}";
    }

    public async Task SetItemsAsync(
        Guid uid,
        IReadOnlyList<LandingItemInput> items,
        CancellationToken ct = default
    )
    {
        // lote aberto, produto repetido, quantidades e caixas já saídas: regras FSS-RF-008 e FSSR-007 (LandingItemRules)
        if (!await db.Landing.AnyAsync(x => x.LndUid == uid, ct))
            throw SalesDocumentService.Missing("Desembarque");
        var current = await db.LandingItem.Where(x => x.LniLndUid == uid).ToListAsync(ct);
        foreach (
            var c in current.Where(c =>
                !c.LniIsDeleted && items.All(i => i.ProductId != c.LniPrdId)
            )
        )
            c.LniIsDeleted = true;
        foreach (var it in items)
        {
            var row = current.FirstOrDefault(c => c.LniPrdId == it.ProductId);
            if (row is null)
                db.LandingItem.Add(
                    new LandingItem
                    {
                        LniUid = Guid.CreateVersion7(),
                        LniLndUid = uid,
                        LniPrdId = it.ProductId,
                        LniBoxes = it.Boxes,
                        LniWeightKg = it.WeightKg,
                        LniFreshnessGrade = it.Grade,
                    }
                );
            else
            {
                row.LniBoxes = it.Boxes;
                row.LniWeightKg = it.WeightKg;
                row.LniFreshnessGrade = it.Grade;
                row.LniIsDeleted = false;
            }
        }
        await SaveAsync(ct);
    }

    /// <summary>Consumidor de fps.fishing.completed.v1: abre o lote do desembarque com as caixas estimadas a bordo (a corrigir na doca).</summary>
    public async Task CreateFromFishingAsync(Guid fisUid, CancellationToken ct = default)
    {
        if (await db.Landing.AnyAsync(l => l.LndFisUid == fisUid, ct))
            return; // idempotente
        var f = await db
            .Fishing.AsNoTracking()
            .Include(x => x.FishingCompletion)
            .FirstOrDefaultAsync(x => x.FisUid == fisUid, ct);
        if (f is null)
            return;
        var est = (
            await db
                .FishingTanksVolumes.AsNoTracking()
                .Where(t => t.FtvFisUid == fisUid && !t.FtvIsDeleted)
                .Select(t => new { t.FtvFshId, t.FtvEstimatedBoxes })
                .ToListAsync(ct)
        )
            .GroupBy(t => t.FtvFshId)
            .Select(g => new { fish = g.Key, boxes = g.Sum(t => t.FtvEstimatedBoxes ?? 0) })
            .ToList();
        var alloc = (
            await db
                .FishingProductionAllocations.AsNoTracking()
                .Where(a => a.FpaFisUid == fisUid && !a.FpaIsDeleted)
                .Select(a => new { a.FpaFshId, a.FpaBoxes })
                .ToListAsync(ct)
        )
            .GroupBy(a => a.FpaFshId)
            .Select(g => new { fish = g.Key, boxes = g.Sum(a => a.FpaBoxes) })
            .ToList();
        var products = await db
            .Product.AsNoTracking()
            .Where(p => p.PrdIsActive && p.PrdFshId != null)
            .ToListAsync(ct);
        var items = est.Select(e =>
                (
                    p: products.FirstOrDefault(p => p.PrdFshId == e.fish),
                    boxes: Math.Max(
                        0,
                        Math.Round(
                            e.boxes - (alloc.FirstOrDefault(a => a.fish == e.fish)?.boxes ?? 0),
                            0
                        )
                    )
                )
            )
            .Where(x => x.p is not null && x.boxes > 0)
            .GroupBy(x => x.p!.PrdId)
            .Select(g => new LandingItemInput(g.Key, g.Sum(x => x.boxes), null, null))
            .ToList();
        await CreateAsync(
            new LandingInput(
                fisUid,
                f.FisVslId,
                f.FishingCompletion?.FcmLandingPorId ?? f.FisDeparturePorId,
                f.FishingCompletion?.FcmActualReturnAt ?? DateTime.UtcNow,
                items,
                $"Aberto automaticamente a partir da pesca {f.FisCode} com as caixas estimadas a bordo (descontados os pagamentos em peixe); confirme na descarga."
            ),
            ct
        );
    }
}
