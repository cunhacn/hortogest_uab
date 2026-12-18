/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Fss;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fss.Services;

/// <summary>
/// Consultas do FSS que veem o estado final da gravação em curso (base + alterações pendentes): saldos das faturas a
/// crédito, faturas em aberto de um comprador e preço em vigor. Usadas pelas regras da gravação e pelos serviços.
/// </summary>
public static class FssChecks
{
    /// <summary>O documento está anulado (DOCUMENT_CANCELLATION, incluindo as anulações ainda não gravadas)?</summary>
    public static async Task<bool> IsCancelledAsync(
        HortoGestDbContext db,
        Guid doc,
        CancellationToken ct = default
    ) =>
        (
            await db.ProjectedAsync(
                db.DocumentCancellation.Where(c => c.DcaSdcUid == doc),
                c => c.DcaSdcUid == doc,
                ct
            )
        ).Count > 0;

    /// <summary>Documentos (de uma lista) que estão anulados.</summary>
    public static async Task<HashSet<Guid>> CancelledAsync(
        HortoGestDbContext db,
        IReadOnlyCollection<Guid> docs,
        CancellationToken ct = default
    ) =>
        docs.Count == 0
            ? []
            : (
                await db.ProjectedAsync(
                    db.DocumentCancellation.Where(c => docs.Contains(c.DcaSdcUid)),
                    c => docs.Contains(c.DcaSdcUid),
                    ct
                )
            )
                .Select(c => c.DcaSdcUid)
                .ToHashSet();

    /// <summary>
    /// Saldo de uma fatura a crédito (FT/ND não anulada): total − imputações de recebimentos em vigor (recibo não anulado) −
    /// notas de crédito em vigor; null se o documento não é uma fatura a crédito. Sem limite inferior (negativo = imputado a mais).
    /// </summary>
    public static async Task<decimal?> OpenBalanceAsync(
        HortoGestDbContext db,
        Guid doc,
        CancellationToken ct = default
    )
    {
        var d = await db.FindAsync<SalesDocument>([doc], ct);
        if (
            d is not { SdcDocType: "FT" or "ND", SdcPaymentTerms: "CREDIT" }
            || await IsCancelledAsync(db, doc, ct)
        )
            return null;
        var allocs = await db.ProjectedAsync(
            db.PaymentAllocation.Where(a => a.PalSdcUid == doc && !a.PalIsDeleted),
            a => a.PalSdcUid == doc && !a.PalIsDeleted,
            ct
        );
        var pays = allocs.Select(a => a.PalPayUid).Distinct().ToList();
        var payments =
            pays.Count == 0
                ? []
                : await db.ProjectedAsync(
                    db.Payment.Where(p => pays.Contains(p.PayUid)),
                    p => pays.Contains(p.PayUid),
                    ct
                );
        var receiptsCancelled = await CancelledAsync(
            db,
            payments.Select(p => p.PayReceiptSdcUid).OfType<Guid>().Distinct().ToList(),
            ct
        );
        var live = payments
            .Where(p =>
                p.PayStatus != "REVERSED"
                && !(p.PayReceiptSdcUid is { } r && receiptsCancelled.Contains(r))
            )
            .Select(p => p.PayUid)
            .ToHashSet();
        var paid = allocs.Where(a => live.Contains(a.PalPayUid)).Sum(a => a.PalAmount);
        var notes = await db.ProjectedAsync(
            db.SalesDocument.Where(n => n.SdcReferenceSdcUid == doc && n.SdcDocType == "NC"),
            n => n.SdcReferenceSdcUid == doc && n.SdcDocType == "NC",
            ct
        );
        var notesCancelled = await CancelledAsync(db, notes.Select(n => n.SdcUid).ToList(), ct);
        var credited = notes
            .Where(n => !notesCancelled.Contains(n.SdcUid))
            .Sum(n => n.SdcGrossTotal);
        return Math.Round(d.SdcGrossTotal - paid - credited, 2);
    }

    /// <summary>Faturas a crédito de um comprador com valor em dívida (Kz convertidos em cêntimos).</summary>
    public static async Task<IReadOnlyList<OpenItem>> OpenItemsAsync(
        HortoGestDbContext db,
        Guid buyer,
        CancellationToken ct = default
    )
    {
        var docs = await db.ProjectedAsync(
            db.SalesDocument.Where(d =>
                d.SdcBuyUid == buyer
                && (d.SdcDocType == "FT" || d.SdcDocType == "ND")
                && d.SdcPaymentTerms == "CREDIT"
            ),
            d =>
                d.SdcBuyUid == buyer
                && d.SdcDocType is "FT" or "ND"
                && d.SdcPaymentTerms == "CREDIT",
            ct
        );
        var items = new List<OpenItem>();
        foreach (var d in docs.OrderBy(d => d.SdcDocumentDate).ThenBy(d => d.SdcSystemEntryAt))
        {
            var open = Math.Max(await OpenBalanceAsync(db, d.SdcUid, ct) ?? 0, 0);
            if (open > 0)
                items.Add(
                    new(
                        d.SdcUid,
                        d.SdcDueDate ?? d.SdcDocumentDate,
                        d.SdcDocumentDate,
                        SalesDocumentService.Cents(open)
                    )
                );
        }
        return items;
    }

    /// <summary>Crédito em vigor do comprador (a autorização mais recente válida hoje, BUYER_CREDIT — UC-FSS-09a).</summary>
    public static async Task<BuyerCredit?> CreditAsync(
        HortoGestDbContext db,
        Guid buyer,
        DateOnly today,
        CancellationToken ct = default
    ) =>
        (
            await db.ProjectedAsync(
                db.BuyerCredit.Where(c => c.BcrBuyUid == buyer && !c.BcrIsDeleted),
                c => c.BcrBuyUid == buyer && !c.BcrIsDeleted,
                ct
            )
        )
            .Where(c => c.BcrValidFrom <= today && (c.BcrValidTo is null || c.BcrValidTo >= today))
            .OrderByDescending(c => c.BcrValidFrom)
            .ThenByDescending(c => c.BcrAuthorizedAt)
            .FirstOrDefault();

    /// <summary>FSSR-003: o comprador está bloqueado enquanto tiver faturas vencidas há mais de FSS_CREDIT_BLOCK_OVERDUE_DAYS dias (calculado).</summary>
    public static async Task<bool> BlockedAsync(
        HortoGestDbContext db,
        Guid buyer,
        DateOnly today,
        CancellationToken ct = default
    )
    {
        var days = (int)await db.ParamAsync("FSS_CREDIT_BLOCK_OVERDUE_DAYS", 15, ct);
        return (await OpenItemsAsync(db, buyer, ct)).Any(i =>
            today.DayNumber - i.Due.DayNumber > days
        );
    }

    /// <summary>O lote está fechado para vendas (fecho em vigor, sem reabertura — LOT_CLOSURE)?</summary>
    public static async Task<bool> LotClosedAsync(
        HortoGestDbContext db,
        Guid landing,
        CancellationToken ct = default
    ) =>
        (
            await db.ProjectedAsync(
                db.LotClosure.Where(c =>
                    c.LclLndUid == landing && !c.LclIsDeleted && c.LclReopenedAt == null
                ),
                c => c.LclLndUid == landing && !c.LclIsDeleted && c.LclReopenedAt == null,
                ct
            )
        ).Count > 0
        || (
            await db.ProjectedAsync(
                db.LotReconciliation.Where(r => r.LrcLndUid == landing),
                r => r.LrcLndUid == landing,
                ct
            )
        ).Count > 0;

    /// <summary>Caixas de um produto já saídas do lote: vendas (FR/FT − NC não anuladas, convertidas em caixas) e saídas não venda.</summary>
    public static async Task<decimal> OutBoxesAsync(
        HortoGestDbContext db,
        Guid landing,
        int product,
        CancellationToken ct = default
    )
    {
        var docs = await db.ProjectedAsync(
            db.SalesDocument.Where(d =>
                d.SdcLndUid == landing
                && (d.SdcDocType == "FR" || d.SdcDocType == "FT" || d.SdcDocType == "NC")
            ),
            d => d.SdcLndUid == landing && d.SdcDocType is "FR" or "FT" or "NC",
            ct
        );
        var cancelled = await CancelledAsync(db, docs.Select(d => d.SdcUid).ToList(), ct);
        var live = docs.Where(d => !cancelled.Contains(d.SdcUid))
            .ToDictionary(d => d.SdcUid, d => d.SdcDocType == "NC" ? -1 : 1);
        var ids = live.Keys.ToList();
        var lines =
            ids.Count == 0
                ? []
                : await db.ProjectedAsync(
                    db.SalesDocumentLine.Where(l =>
                        ids.Contains(l.SdlSdcUid) && l.SdlPrdId == product
                    ),
                    l => ids.Contains(l.SdlSdcUid) && l.SdlPrdId == product,
                    ct
                );
        var p = await db.FindAsync<Product>([product], ct);
        var sold = lines.Sum(l => Boxes(l.SdlQuantity, p) * live[l.SdlSdcUid]);
        var other = (
            await db.ProjectedAsync(
                db.LotClosureItem.Where(i =>
                    i.LciLndUid == landing && i.LciPrdId == product && !i.LciIsDeleted
                ),
                i => i.LciLndUid == landing && i.LciPrdId == product && !i.LciIsDeleted,
                ct
            )
        ).Sum(i => i.LciBoxes);
        return Math.Round(sold + other, 1);
    }

    /// <summary>Caixas de uma quantidade vendida: caixas, ou peso a dividir pelo peso nominal da caixa.</summary>
    public static decimal Boxes(decimal quantity, Product? p) =>
        p is null || p.PrdUomCode is "BX" or "H87" ? quantity
        : p.PrdNominalWeightKg is > 0 ? Math.Round(quantity / p.PrdNominalWeightKg.Value, 1)
        : quantity;

    /// <summary>Preço em vigor de um produto (FSS-RF-009): o do lote, se existir, senão o geral; entre os válidos no instante, o mais recente.</summary>
    public static Task<ProductPrice?> CurrentPriceAsync(
        HortoGestDbContext db,
        int productId,
        Guid? landing,
        DateTime at,
        CancellationToken ct = default
    ) =>
        db
            .ProductPrice.AsNoTracking()
            .Where(p =>
                p.PrcPrdId == productId
                && !p.PrcIsDeleted
                && p.PrcValidFrom <= at
                && (p.PrcValidTo == null || p.PrcValidTo > at)
                && (p.PrcLndUid == null || p.PrcLndUid == landing)
            )
            .OrderByDescending(p => p.PrcLndUid != null)
            .ThenByDescending(p => p.PrcValidFrom)
            .FirstOrDefaultAsync(ct);
}
