/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Infrastructure.Rules;

/// <summary>Regra tipada.</summary>
public abstract class EntityRule<T> : IEntityRule
    where T : class
{
    public IReadOnlyCollection<Type> Types { get; } = [typeof(T)];

    ValueTask IEntityRule.DeriveAsync(RuleContext ctx, EntityEntry entry, CancellationToken ct) =>
        DeriveAsync(ctx, entry.Context.Entry((T)entry.Entity), ct);

    ValueTask IEntityRule.ValidateAsync(RuleContext ctx, EntityEntry entry, CancellationToken ct) =>
        ValidateAsync(ctx, entry.Context.Entry((T)entry.Entity), ct);

    protected virtual ValueTask DeriveAsync(
        RuleContext ctx,
        EntityEntry<T> e,
        CancellationToken ct
    ) => ValueTask.CompletedTask;

    protected virtual ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<T> e,
        CancellationToken ct
    ) => ValueTask.CompletedTask;
}
