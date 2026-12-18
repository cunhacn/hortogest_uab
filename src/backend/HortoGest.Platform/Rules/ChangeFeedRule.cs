/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Globalization;
using System.Reflection;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Infrastructure.Rules;
using HortoGest.Platform.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Platform.Rules;

/// <summary>
/// Feed de alterações para a sincronização (plt.CHANGE_LOG) — antes o trigger plt.fn_log_change em cada tabela sincronizada:
/// uma linha por inserção (I), alteração (U) ou eliminação lógica (D), com a embarcação de âmbito quando a tabela a tem.
/// </summary>
public sealed class ChangeFeedRule : IEntityRule
{
    private sealed record Feed(
        string Table,
        PropertyInfo Pk,
        PropertyInfo? Deleted,
        PropertyInfo? Scope
    );

    private readonly Dictionary<Type, Feed> _feeds = [];

    public ChangeFeedRule(TableCatalog catalog)
    {
        foreach (var t in catalog.All.Where(t => t.Sync))
        {
            var type = EntityTypes.Of(t.Name);
            if (type is null)
                continue;
            var pk = type.GetProperty(EntityTypes.Pascal(t.Pk))!;
            var del = type.GetProperty(EntityTypes.Pascal(t.Prefix + "_IS_DELETED"));
            var scope = type.GetProperty(EntityTypes.Pascal(t.Prefix + "_VSL_ID"));
            _feeds[type] = new Feed(t.Name, pk, del, scope);
        }
        Types = _feeds.Keys.ToList();
    }

    public IReadOnlyCollection<Type> Types { get; }

    public ValueTask DeriveAsync(RuleContext ctx, EntityEntry e, CancellationToken ct)
    {
        if (
            e.State is not (EntityState.Added or EntityState.Modified)
            || !_feeds.TryGetValue(e.Entity.GetType(), out var f)
        )
            return ValueTask.CompletedTask;
        var key = f.Pk.GetValue(e.Entity) switch
        {
            Guid g => g.ToString(),
            var v => Convert.ToString(v, CultureInfo.InvariantCulture)!,
        };
        var op =
            e.State == EntityState.Added ? 'I'
            : f.Deleted?.GetValue(e.Entity) is true ? 'D'
            : 'U';
        ctx.Db.ChangeLog.Add(
            new ChangeLog
            {
                ChgTableName = f.Table,
                ChgRowKey = key,
                ChgOperation = op,
                ChgChangedAt = ctx.Now,
                ChgScopeVslId = f.Scope?.GetValue(e.Entity) as int?,
            }
        );
        return ValueTask.CompletedTask;
    }
}
