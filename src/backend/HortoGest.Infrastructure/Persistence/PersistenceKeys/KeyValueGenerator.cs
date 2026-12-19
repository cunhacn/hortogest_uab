/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.ValueGeneration;

namespace HortoGest.Infrastructure.Persistence.Keys;

/// <summary>
/// Chaves inteiras da tabela de chaves (padrão "Key Table", Fowler — PoEAA, 2002): geradas na aplicação, por blocos,
/// em vez de AUTO_INCREMENT — a chave é conhecida antes da gravação (regras, registos ligados e mensagens do outbox).
/// </summary>
public sealed class KeyValueGenerator(string sequence, Type clrType) : ValueGenerator
{
    public override bool GeneratesTemporaryValues => false;

    public static ValueGenerator For(IProperty property, ITypeBase type)
    {
        var et = (IEntityType)type;
        var seq = et.FindAnnotation(PhysicalModel.LogicalTable)?.Value as string ?? et.ClrType.Name;
        return new KeyValueGenerator(
            seq.ToLowerInvariant(),
            Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType
        );
    }

    private object Convert(long v) =>
        clrType == typeof(int) ? (object)checked((int)v)
        : clrType == typeof(short) ? (object)checked((short)v)
        : (object)v;

    protected override object NextValue(EntityEntry entry) =>
        Convert(KeyAllocator.Next(entry.Context, entry.Metadata, sequence));

    public override async ValueTask<object?> NextAsync(
        EntityEntry entry,
        CancellationToken cancellationToken = default
    ) =>
        Convert(
            await KeyAllocator.NextAsync(entry.Context, entry.Metadata, sequence, cancellationToken)
        );
}
