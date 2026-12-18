/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json;
using HortoGest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HortoGest.Platform;

/// <summary>
/// Publicação assíncrona do Transactional Outbox (ADR-005): lê um lote de mensagens por processar e trata cada uma na sua
/// própria transação, depois de a reclamar com um bloqueio de linha que salta as já reclamadas por outro worker (MySQL 8:
/// SELECT … FOR UPDATE SKIP LOCKED). Falhas incrementam <c>OBX_ATTEMPTS</c>; após
/// <see cref="MaxAttempts"/> a mensagem fica parada para análise.
/// </summary>
public sealed class OutboxDispatcher(IServiceScopeFactory scopes, ILogger<OutboxDispatcher> log)
{
    public const int MaxAttempts = 10;

    /// <summary>Despacha o outbox da empresa por omissão do scope (DefaultTenant) — usado nos testes.</summary>
    public Task<int> DispatchAsync(int batch = 100, CancellationToken ct = default) =>
        DispatchAsync(null, batch, ct);

    /// <summary>Despacha um lote do outbox da base de <paramref name="tenant"/> (cada empresa tem o seu outbox).</summary>
    public async Task<int> DispatchAsync(
        Infrastructure.Tenancy.Catalog.TenantInfo? tenant,
        int batch = 100,
        CancellationToken ct = default
    )
    {
        await using var scope = scopes.CreateAsyncScope();
        if (tenant is not null)
            scope
                .ServiceProvider.GetRequiredService<Infrastructure.Tenancy.ITenantContext>()
                .Set(tenant, "JOB");
        var db = scope.ServiceProvider.GetRequiredService<HortoGestDbContext>();
        var handlers = scope
            .ServiceProvider.GetServices<IIntegrationEventHandler>()
            .ToLookup(h => h.EventType);
        var ids = await db
            .OutboxMessage.AsNoTracking()
            .Where(m => m.ObxProcessedAt == null && m.ObxAttempts < MaxAttempts)
            .OrderBy(m => m.ObxOccurredAt)
            .Select(m => m.ObxId)
            .Take(batch)
            .ToListAsync(ct);
        var done = 0;
        foreach (var id in ids)
        {
            db.ChangeTracker.Clear();
            string? error = null;
            Exception? failure = null;
            await using (var tx = await db.Database.BeginTransactionAsync(ct))
            {
                try
                {
                    if (!await ClaimAsync(db, id, ct))
                    {
                        await tx.RollbackAsync(ct);
                        continue;
                    }
                    var m = await db.OutboxMessage.FirstOrDefaultAsync(
                        x => x.ObxId == id && x.ObxProcessedAt == null,
                        ct
                    );
                    if (m is null)
                    {
                        await tx.RollbackAsync(ct);
                        continue;
                    }
                    using var doc = JsonDocument.Parse(m.ObxPayload);
                    var data = doc.RootElement.TryGetProperty("data", out var d)
                        ? d
                        : doc.RootElement;
                    foreach (var h in handlers[m.ObxEventType])
                        await h.HandleAsync(m.ObxId, data, db, ct);
                    m.ObxProcessedAt = DateTime.UtcNow;
                    m.ObxLastError = null;
                    await db.SaveChangesAsync(ct);
                    await tx.CommitAsync(ct);
                    done++;
                    continue;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    await tx.RollbackAsync(ct);
                    failure = ex;
                    error = ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message;
                }
            }
            db.ChangeTracker.Clear();
            var failed = await db.OutboxMessage.FirstAsync(x => x.ObxId == id, ct);
            failed.ObxAttempts++;
            failed.ObxLastError = error;
            await db.SaveChangesAsync(ct);
            done++;
            log.LogWarning(
                failure,
                "Outbox {Id} ({Type}) falhou na tentativa {N}",
                failed.ObxId,
                failed.ObxEventType,
                failed.ObxAttempts
            );
        }
        return done;
    }

    /// <summary>Reclama a mensagem na transação atual; falso se outro worker já a tem.</summary>
    private static async Task<bool> ClaimAsync(HortoGestDbContext db, Guid id, CancellationToken ct)
    {
        var conn = db.Database.GetDbConnection();
        await using var cmd = conn.CreateCommand();
        cmd.Transaction = db.Database.CurrentTransaction!.GetDbTransaction();
        // MySQL 8: FOR UPDATE SKIP LOCKED — cada worker reclama mensagens diferentes sem esperar pelos outros
        cmd.CommandText =
            "SELECT 1 FROM plt_outbox_message WHERE obx_id = @id AND obx_processed_at IS NULL FOR UPDATE SKIP LOCKED";
        var p = cmd.CreateParameter();
        p.ParameterName = "id";
        p.Value = id;
        cmd.Parameters.Add(p);
        return await cmd.ExecuteScalarAsync(ct) is not null and not DBNull;
    }
}
