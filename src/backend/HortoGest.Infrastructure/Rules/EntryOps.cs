/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Infrastructure.Rules;

/// <summary>Operação de uma gravação sobre um registo, para as regras de negócio (inserção, alteração, eliminação).</summary>
public static class EntryOps
{
    public static bool Inserting(this EntityEntry e) => e.State == EntityState.Added;

    public static bool Updating(this EntityEntry e) => e.State == EntityState.Modified;

    public static bool Deleting(this EntityEntry e) => e.State == EntityState.Deleted;

    public static bool Writing(this EntityEntry e) =>
        e.State is EntityState.Added or EntityState.Modified;

    /// <summary>Alguma das propriedades mudou (numa inserção, todas).</summary>
    public static bool Changed(this EntityEntry e, params string[] props) =>
        e.State == EntityState.Added
        || (
            e.State == EntityState.Modified
            && props.Any(p => !Equals(e.Property(p).OriginalValue, e.Property(p).CurrentValue))
        );

    /// <summary>Valor antes da gravação.</summary>
    public static T Old<T>(this EntityEntry e, string prop) => (T)e.Property(prop).OriginalValue!;
}
