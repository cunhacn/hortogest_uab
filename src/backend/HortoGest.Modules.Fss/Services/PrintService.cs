/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Ownership;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fss.Services;

/// <summary>UC-FSS-14 — impressões do talão e 2.ª vias (fss.PRINT_RECORD); a partir da segunda impressão o talão é uma 2.ª via.</summary>
[UseCase("UC-FSS-14")]
[Owns(typeof(PrintRecord))]
public sealed class PrintService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task<int> RecordAsync(
        Guid sdcUid,
        Guid? by,
        string channel,
        Guid? uid = null,
        Guid? device = null,
        DateTime? at = null,
        CancellationToken ct = default
    )
    {
        if (!await Db.SalesDocument.AnyAsync(d => d.SdcUid == sdcUid, ct))
            throw SalesDocumentService.Missing("Documento");
        if (uid is { } k && await Db.PrintRecord.AnyAsync(p => p.PrrUid == k, ct))
            return await CountAsync(sdcUid, ct);
        Db.PrintRecord.Add(
            new PrintRecord
            {
                PrrUid = uid ?? Guid.CreateVersion7(),
                PrrSdcUid = sdcUid,
                PrrPrintedAt = at?.ToUniversalTime() ?? DateTime.UtcNow,
                PrrPrintedBy = by,
                PrrChannel = channel,
                PrrOriginDevId = device,
            }
        );
        await SaveAsync(ct);
        return await CountAsync(sdcUid, ct);
    }

    public Task<int> CountAsync(Guid sdcUid, CancellationToken ct = default) =>
        Db.PrintRecord.CountAsync(p => p.PrrSdcUid == sdcUid && !p.PrrIsDeleted, ct);
}
