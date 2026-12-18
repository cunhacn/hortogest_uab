/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Rules;
using HortoGest.Modules.Fss.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fss.Rules;

/// <summary>Anulação (UC-FSS-08b, FSS-RF-012): com motivo, uma só vez, sem notas de crédito/débito em vigor nem recebimentos imputados; é definitiva.</summary>
public sealed class DocumentCancellationRules : EntityRule<DocumentCancellation>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<DocumentCancellation> e,
        CancellationToken ct
    )
    {
        if (e.Deleting() || e.Updating())
        {
            ctx.Fail("FSSR-004", "Não é possível reverter a anulação de um documento.");
            return;
        }
        if (!e.Inserting())
            return;
        var a = e.Entity;
        var db = ctx.Db;
        var uid = a.DcaSdcUid;
        if (string.IsNullOrWhiteSpace(a.DcaReason))
            ctx.Fail("FSS-RF-012", "Indique o motivo da anulação.");
        if (
            (
                await ctx.ProjectedAsync(
                    db.DocumentCancellation.Where(x => x.DcaSdcUid == uid),
                    x => x.DcaSdcUid == uid,
                    ct
                )
            ).Count > 1
        )
            ctx.Fail("FSS-RF-012", "O documento já está anulado.");
        var notes = await ctx.ProjectedAsync(
            db.SalesDocument.Where(n => n.SdcReferenceSdcUid == uid),
            n => n.SdcReferenceSdcUid == uid,
            ct
        );
        var cancelledNotes = await FssChecks.CancelledAsync(
            db,
            notes.Select(n => n.SdcUid).ToList(),
            ct
        );
        if (notes.Any(n => !cancelledNotes.Contains(n.SdcUid)))
            ctx.Fail(
                "FSS-RF-012",
                "O documento tem notas de crédito/débito em vigor: anule-as primeiro."
            );
        if (await db.FindAsync<SalesDocument>([uid], ct) is { SdcDocType: "FT" or "ND" })
        {
            var receipts = await db
                .PaymentAllocation.AsNoTracking()
                .Where(x =>
                    x.PalSdcUid == uid && !x.PalIsDeleted && x.PalPayU.PayStatus != "REVERSED"
                )
                .Select(x => x.PalPayU.PayReceiptSdcUid)
                .ToListAsync(ct);
            var cancelledReceipts = await FssChecks.CancelledAsync(
                db,
                receipts.OfType<Guid>().ToList(),
                ct
            );
            if (receipts.Any(r => r is null || !cancelledReceipts.Contains(r.Value)))
                ctx.Fail(
                    "FSS-RF-012",
                    "A fatura tem recebimentos imputados: anule primeiro os recibos."
                );
        }
    }
}
