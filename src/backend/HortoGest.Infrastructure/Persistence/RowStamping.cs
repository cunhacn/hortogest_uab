/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace HortoGest.Infrastructure.Persistence;

/// <summary>
/// Carimbos de linha na aplicação (substitui o trigger core.fn_touch_row e os DEFAULT now(), ADR-041):
/// <list type="bullet">
/// <item>inserção — &lt;P&gt;_CREATED_AT e as colunas com DEFAULT now() ficam com a hora UTC; &lt;P&gt;_ROW_VERSION = 1;</item>
/// <item>alteração — &lt;P&gt;_UPDATED_AT = agora; &lt;P&gt;_ROW_VERSION = original + 1 (o original vai na cláusula WHERE: concorrência otimista em todos os motores).</item>
/// </list>
/// Corre antes das regras de negócio e da auditoria, que já veem os valores finais.
/// </summary>
public sealed class RowStamping(TimeProvider? time = null) : SaveChangesInterceptor
{
    public static readonly RowStamping Instance = new();

    private DateTime Now => (time ?? TimeProvider.System).GetUtcNow().UtcDateTime;

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result
    )
    {
        if (eventData.Context is { } db)
            Stamp(db.ChangeTracker, Now);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        if (eventData.Context is { } db)
            Stamp(db.ChangeTracker, Now);
        return ValueTask.FromResult(result);
    }

    public static void Stamp(ChangeTracker tracker, DateTime now)
    {
        tracker.DetectChanges();
        foreach (var e in tracker.Entries())
        {
            if (e.State == EntityState.Added)
                Added(e, now);
            else if (e.State == EntityState.Modified)
                Modified(e, now);
        }
    }

    public static void Added(EntityEntry e, DateTime now)
    {
        foreach (var p in e.Properties)
        {
            var m = p.Metadata;
            if (m.Name.EndsWith("RowVersion", StringComparison.Ordinal) && m.ClrType == typeof(int))
            {
                if (p.CurrentValue is 0 or null)
                    p.CurrentValue = 1;
            }
            else if (
                (
                    m.Name.EndsWith("CreatedAt", StringComparison.Ordinal)
                    || m.FindAnnotation(PhysicalModel.DefaultNow) is not null
                )
                && (m.ClrType == typeof(DateTime) || m.ClrType == typeof(DateTime?))
                && (p.CurrentValue is null || (p.CurrentValue is DateTime d && d == default))
            )
            {
                p.CurrentValue = now;
            }
        }
    }

    public static void Modified(EntityEntry e, DateTime now)
    {
        if (!e.Properties.Any(p => p.IsModified))
            return;
        foreach (var p in e.Properties)
        {
            var m = p.Metadata;
            if (m.Name.EndsWith("RowVersion", StringComparison.Ordinal) && m.ClrType == typeof(int))
            {
                // só se o código não a alterou explicitamente (ex.: sincronização que aplica a versão do servidor)
                if (!p.IsModified)
                {
                    p.CurrentValue = ((int?)p.OriginalValue ?? 0) + 1;
                    p.IsModified = true;
                }
            }
            else if (
                m.Name.EndsWith("UpdatedAt", StringComparison.Ordinal)
                && (m.ClrType == typeof(DateTime) || m.ClrType == typeof(DateTime?))
                && !p.IsModified
            )
            {
                p.CurrentValue = now;
            }
        }
    }
}
