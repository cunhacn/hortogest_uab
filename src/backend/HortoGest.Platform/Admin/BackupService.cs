/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Infrastructure.Ownership;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Platform.Admin;

/// <summary>
/// UC-PLT-10 — registo das cópias de segurança da base da empresa (plt.BACKUP_RECORD). A cópia é feita pela ferramenta do
/// servidor (mysqldump ou cópia física do MySQL); este serviço regista o início, o fim, o tamanho, o local e o resultado.
/// </summary>
[UseCase("UC-PLT-10")]
[Owns(typeof(BackupRecord))]
public sealed class BackupService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task<BackupRecord> StartAsync(string location, CancellationToken ct = default)
    {
        var b = new BackupRecord
        {
            BkrLocation = location,
            BkrStartedAt = DateTime.UtcNow,
            BkrResult = "RUNNING",
        };
        Db.BackupRecord.Add(b);
        await SaveAsync(ct);
        return b;
    }

    public async Task<BackupRecord?> FinishAsync(
        int id,
        bool ok,
        long? sizeBytes,
        string? message,
        CancellationToken ct = default
    )
    {
        var b = await Db.BackupRecord.FirstOrDefaultAsync(x => x.BkrId == id, ct);
        if (b is null)
            return null;
        b.BkrFinishedAt = DateTime.UtcNow;
        b.BkrResult = ok ? "OK" : "FAILED";
        b.BkrSizeBytes = sizeBytes;
        b.BkrMessage = message;
        await SaveAsync(ct);
        return b;
    }

    public Task<List<BackupRecord>> ListAsync(int take = 50, CancellationToken ct = default) =>
        Db
            .BackupRecord.AsNoTracking()
            .OrderByDescending(b => b.BkrStartedAt)
            .Take(take)
            .ToListAsync(ct);
}
