/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Ownership;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fss.Services;

/// <summary>
/// UC-FSS-08b — anulação de um documento com motivo (fss.DOCUMENT_CANCELLATION, FSS-RF-012). O documento não é
/// alterado: o estado A é derivado, os pagamentos do documento deixam de contar e o stock volta ao lote (vistas, ADR-053);
/// a anulação é comunicada à AGT (UC-FSS-11a).
/// </summary>
[UseCase("UC-FSS-08b")]
[Owns(typeof(DocumentCancellation))]
public sealed class DocumentCancellationService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task CancelAsync(
        Guid uid,
        string reason,
        Guid userId,
        CancellationToken ct = default
    )
    {
        var d = await Db.SalesDocument.AsNoTracking().FirstOrDefaultAsync(x => x.SdcUid == uid, ct)
            ?? throw SalesDocumentService.Missing("Documento");
        // motivo, documento já anulado, notas em vigor e recebimentos imputados: DocumentCancellationRules (FSS-RF-012)
        Db.DocumentCancellation.Add(
            new DocumentCancellation
            {
                DcaUid = Guid.CreateVersion7(),
                DcaSdcUid = uid,
                DcaReason = reason?.Trim() ?? "",
                DcaCancelledAt = DateTime.UtcNow,
                DcaCancelledBy = userId,
            }
        );
        var no = await Db
            .DocumentCertification.AsNoTracking()
            .Where(c => c.DceSdcUid == uid)
            .Select(c => c.DceDocumentNo)
            .FirstOrDefaultAsync(ct);
        Outbox.Publish(
            Db,
            "FSS",
            "fss.document.cancelled.v1",
            new
            {
                sdcUid = uid,
                documentNo = no,
                reason,
            }
        );
        await SaveAsync(ct);
    }
}
