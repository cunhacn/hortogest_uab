/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Infrastructure.Rules;

/// <summary>Consultas que veem o estado final da gravação em curso (base + alterações pendentes no contexto).</summary>
public static class DbProjection
{
    /// <summary>Linhas da consulta na base, com as entidades acompanhadas pelo contexto sobrepostas (inseridas, alteradas, eliminadas).</summary>
    public static async Task<List<T>> ProjectedAsync<T>(
        this HortoGestDbContext db,
        IQueryable<T> fromDb,
        Func<T, bool> belongs,
        CancellationToken ct
    )
        where T : class
    {
        var rows = await fromDb.AsNoTracking().ToListAsync(ct);
        var key = db.Model.FindEntityType(typeof(T))!.FindPrimaryKey()!.Properties;
        object KeyOf(T x) =>
            string.Join("|", key.Select(k => db.Entry(x).Property(k.Name).CurrentValue));
        object KeyOfDb(T x) => string.Join("|", key.Select(k => k.PropertyInfo!.GetValue(x)));
        var byKey = rows.ToDictionary(KeyOfDb);
        foreach (var e in db.ChangeTracker.Entries<T>().ToList())
        {
            var k = KeyOf(e.Entity);
            if (e.State == EntityState.Deleted)
                byKey.Remove(k);
            else if (e.State != EntityState.Detached)
                byKey[k] = e.Entity;
        }
        return byKey.Values.Where(belongs).ToList();
    }

    /// <summary>Um registo pela chave: o acompanhado pelo contexto (com as alterações pendentes) ou o da base.</summary>
    public static async Task<T?> CurrentAsync<T>(
        this HortoGestDbContext db,
        object key,
        CancellationToken ct
    )
        where T : class => await db.FindAsync<T>([key], ct);

    /// <summary>Parâmetro do sistema como número (plt.SYSTEM_PARAMETER), com valor por omissão.</summary>
    public static async Task<decimal> ParamAsync(
        this HortoGestDbContext db,
        string code,
        decimal fallback,
        CancellationToken ct = default
    )
    {
        var v = (
            await db.SystemParameter.AsNoTracking().FirstOrDefaultAsync(p => p.ParCode == code, ct)
        )?.ParValue;
        return decimal.TryParse(
            v,
            System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture,
            out var d
        )
            ? d
            : fallback;
    }
}
