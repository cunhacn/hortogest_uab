/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Runtime.CompilerServices;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace HortoGest.Infrastructure.Rules;

/// <summary>
/// Executa as regras de negócio (<see cref="IEntityRule"/>) em cada SaveChanges do contexto das empresas, em todos os
/// motores (ADR-041): carimbos, derivações até não haver alterações novas, carimbos das linhas criadas pelas regras e,
/// por fim, as validações sobre o estado final. Qualquer violação lança <see cref="DomainException"/> e nada é gravado.
/// </summary>
public sealed class BusinessRulesInterceptor(
    IEnumerable<IEntityRule> rules,
    TimeProvider? time = null
) : SaveChangesInterceptor
{
    private readonly Dictionary<Type, IEntityRule[]> _byType = rules
        .SelectMany(r => r.Types.Select(t => (t, r)))
        .GroupBy(x => x.t)
        .ToDictionary(g => g.Key, g => g.Select(x => x.r).ToArray());
    private readonly System.Collections.Concurrent.ConcurrentDictionary<
        Type,
        IEntityRule[]
    > _resolved = new();

    private static readonly ConditionalWeakTable<DbContext, object> Running = new();

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result
    )
    {
        if (eventData.Context is HortoGestDbContext db)
            RunAsync(db, CancellationToken.None).GetAwaiter().GetResult();
        return result;
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        if (eventData.Context is HortoGestDbContext db)
            await RunAsync(db, cancellationToken);
        return result;
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        if (eventData.Context is HortoGestDbContext { Database.CurrentTransaction: null } db)
            db.Changes.Reason = null;
        return result;
    }

    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default
    )
    {
        if (eventData.Context is HortoGestDbContext { Database.CurrentTransaction: null } db)
            db.Changes.Reason = null;
        return ValueTask.FromResult(result);
    }

    private async Task RunAsync(HortoGestDbContext db, CancellationToken ct)
    {
        if (_byType.Count == 0 || db.SkipRules)
            return;
        if (Running.TryGetValue(db, out _))
            return; // gravações feitas pelas próprias regras
        Running.Add(db, new object());
        try
        {
            var now = (time ?? TimeProvider.System).GetUtcNow().UtcDateTime;
            var ctx = new RuleContext(db, now);
            var derived = new HashSet<(object, EntityState)>(ReferenceEqualityComparer2.Instance);
            for (var round = 0; round < 10; round++)
            {
                db.ChangeTracker.DetectChanges();
                var todo = db
                    .ChangeTracker.Entries()
                    .Where(e =>
                        e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                        && !derived.Contains((e.Entity, e.State))
                    )
                    .ToList();
                if (todo.Count == 0)
                    break;
                foreach (var e in todo)
                {
                    derived.Add((e.Entity, e.State));
                    if (e.State == EntityState.Added)
                        RowStamping.Added(e, now);
                    else if (e.State == EntityState.Modified)
                        RowStamping.Modified(e, now);
                    foreach (var r in For(e.Entity.GetType()))
                        await r.DeriveAsync(ctx, e, ct);
                }
            }
            db.ChangeTracker.DetectChanges();
            foreach (
                var e in db
                    .ChangeTracker.Entries()
                    .Where(e =>
                        e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                    )
                    .ToList()
            )
            foreach (var r in For(e.Entity.GetType()))
                await r.ValidateAsync(ctx, e, ct);
            if (ctx.Violations.Count > 0)
                throw new DomainException(
                    ctx.Violations.DistinctBy(v => (v.RuleId, v.Message)).ToList()
                );
        }
        finally
        {
            Running.Remove(db);
        }
    }

    /// <summary>Regras de um tipo: as do próprio tipo (ou da classe base) e as globais (registadas para object).</summary>
    private IEntityRule[] For(Type t) => _resolved.GetOrAdd(t, x =>
        {
            IEntityRule[] own = [];
            for (var c = x; c is not null && c != typeof(object); c = c.BaseType)
                if (_byType.TryGetValue(c, out var r))
                {
                    own = r;
                    break;
                }
            return _byType.TryGetValue(typeof(object), out var all) ? [.. own, .. all] : own;
        });

    private sealed class ReferenceEqualityComparer2 : IEqualityComparer<(object, EntityState)>
    {
        public static readonly ReferenceEqualityComparer2 Instance = new();

        public bool Equals((object, EntityState) x, (object, EntityState) y) =>
            ReferenceEquals(x.Item1, y.Item1) && x.Item2 == y.Item2;

        public int GetHashCode((object, EntityState) o) =>
            HashCode.Combine(RuntimeHelpers.GetHashCode(o.Item1), o.Item2);
    }
}
