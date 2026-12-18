/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Runtime.CompilerServices;
using System.Text.Json;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Plt;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace HortoGest.Infrastructure;

/// <summary>
/// Preenche &lt;P&gt;_CREATED_BY / &lt;P&gt;_UPDATED_BY e escreve plt.AUDIT_LOG (PLT-RF-008) para cada criação,
/// alteração e eliminação, com valores antes/depois. Tabelas de alto volume ou técnicas são excluídas.
/// </summary>
public sealed class AuditInterceptor(IRequestContext ctx) : SaveChangesInterceptor
{
    private static readonly HashSet<Type> Excluded =
    [
        typeof(AuditLog),
        typeof(ChangeLog),
        typeof(SyncInbox),
        typeof(SyncCheckpoint),
        typeof(OutboxMessage),
        typeof(VesselPosition),
        typeof(ClimateInfo),
        typeof(SeaCurrentsInfo),
        typeof(SeaTidesInfo),
        typeof(Notification),
        typeof(VesselStatusChange),
        typeof(VesselLifecycleChange),
        typeof(VesselPartnersHistory),
    ];

    private static readonly HashSet<string> Sensitive = new(StringComparer.Ordinal)
    {
        "DevPublicKeyPem",
        "DevPushToken",
        "SgkPublicKeyPem",
    };

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        if (eventData.Context is { } db)
            Stamp(db);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result
    )
    {
        if (eventData.Context is { } db)
            Stamp(db);
        return base.SavingChanges(eventData, result);
    }

    /// <summary>
    /// Inserções com chave gerada pela base (identity): antes de gravar a chave é temporária. O audit_log é só de acréscimo
    /// (PLTR-004, sem UPDATE), por isso o registo destas inserções só é criado depois de gravar, com a chave e os valores finais,
    /// numa segunda gravação (na mesma transação quando o serviço abriu uma).
    /// </summary>
    private static readonly ConditionalWeakTable<
        DbContext,
        List<(AuditLog Audit, EntityEntry Entry)>
    > Pending = new();

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default
    )
    {
        if (eventData.Context is { } db && Complete(db))
            await db.SaveChangesAsync(cancellationToken);
        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        if (eventData.Context is { } db && Complete(db))
            db.SaveChanges();
        return base.SavedChanges(eventData, result);
    }

    private static bool Complete(DbContext db)
    {
        if (!Pending.TryGetValue(db, out var list) || list.Count == 0)
            return false;
        Pending.Remove(db);
        foreach (var (a, e) in list)
        {
            a.AudEntityKey = KeyOf(e);
            a.AudNewValues = Json(e, original: false, all: true);
        }
        db.Set<AuditLog>().AddRange(list.Select(x => x.Audit));
        return true;
    }

    private void Stamp(DbContext db)
    {
        var audits = new List<AuditLog>();
        var pending = new List<(AuditLog, EntityEntry)>();
        foreach (var e in db.ChangeTracker.Entries().ToList())
        {
            if (e.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
                continue;
            var props = e.Properties.ToDictionary(p => p.Metadata.Name);
            if (e.State == EntityState.Added && ctx.UserId is { } uid)
                foreach (
                    var p in props.Values.Where(p =>
                        p.Metadata.Name.EndsWith("CreatedBy", StringComparison.Ordinal)
                        && p.CurrentValue is null
                    )
                )
                    p.CurrentValue = uid;
            if (e.State == EntityState.Modified)
                foreach (
                    var p in props.Values.Where(p =>
                        p.Metadata.Name.EndsWith("UpdatedBy", StringComparison.Ordinal)
                    )
                )
                    p.CurrentValue = ctx.UserId;
            if (e.State == EntityState.Added && ctx.DeviceId is { } did)
                foreach (
                    var p in props.Values.Where(p =>
                        p.Metadata.Name.EndsWith("OriginDevId", StringComparison.Ordinal)
                        && p.CurrentValue is null
                    )
                )
                    p.CurrentValue = did;

            if (Excluded.Contains(e.Entity.GetType()))
                continue;
            var audit = new AuditLog
            {
                AudOccurredAt = DateTime.UtcNow,
                AudUsrId = ctx.UserId,
                AudDevId = ctx.DeviceId,
                AudAction = e.State switch
                {
                    EntityState.Added => "CREATE",
                    EntityState.Modified => "UPDATE",
                    _ => "DELETE",
                },
                AudEntityName = EntityName(e),
                AudEntityKey = KeyOf(e),
                AudOldValues = e.State == EntityState.Added ? null : Json(e, original: true),
                AudNewValues = e.State == EntityState.Deleted ? null : Json(e, original: false),
                AudIpAddress = ctx.IpAddress,
                AudCorrelationId = ctx.CorrelationId,
            };
            if (e.State == EntityState.Added && e.Properties.Any(p => p.IsTemporary))
                pending.Add((audit, e));
            else
                audits.Add(audit);
        }
        db.Set<AuditLog>().AddRange(audits);
        if (pending.Count > 0)
            Pending.AddOrUpdate(db, pending);
    }

    /// <summary>Nome lógico da tabela (SYSTEM_PARAMETER) — não o físico (plt_system_parameter).</summary>
    private static string? EntityName(EntityEntry e) =>
        (
            e.Metadata.FindAnnotation(
                HortoGest.Infrastructure.Persistence.PhysicalModel.LogicalTable
            )?.Value as string
        )
            ?.Split('.')[^1]
            .ToUpperInvariant()
        ?? e.Metadata.GetTableName()?.ToUpperInvariant();

    private static string? KeyOf(EntityEntry e)
    {
        var key = e.Metadata.FindPrimaryKey();
        if (key is null)
            return null;
        var parts = key.Properties.Select(p => e.Property(p.Name).CurrentValue?.ToString());
        var k = string.Join("|", parts);
        return k.Length > 64 ? k[..64] : k;
    }

    private static string Json(EntityEntry e, bool original, bool all = false)
    {
        var dict = new Dictionary<string, object?>();
        foreach (var p in e.Properties)
        {
            if (Sensitive.Contains(p.Metadata.Name))
                continue;
            if (!all && e.State == EntityState.Modified && !p.IsModified)
                continue;
            dict[p.Metadata.GetColumnName()] = original ? p.OriginalValue : p.CurrentValue;
        }
        return JsonSerializer.Serialize(dict);
    }
}
