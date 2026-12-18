/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Infrastructure.Persistence;

/// <summary>
/// Substitutos de <c>ExecuteUpdate</c>/<c>ExecuteDelete</c> (ADR-041): carregam as linhas, alteram-nas e gravam com
/// <c>SaveChanges</c>, para que as regras de negócio, o carimbo de versão (row_version/updated_at), o registo de alterações
/// da sincronização e a auditoria corram como em qualquer outra alteração — antes isto era feito por triggers.
/// Os <c>Execute*</c> em massa ficam reservados a tabelas técnicas sem regras (ex.: limpezas de filas).
/// </summary>
public static class TrackedBulk
{
    /// <summary>Altera cada linha do filtro e grava; devolve o número de linhas alteradas.</summary>
    public static async Task<int> UpdateEachAsync<T>(
        this DbContext db,
        IQueryable<T> query,
        Action<T> set,
        CancellationToken ct = default
    )
        where T : class
    {
        var rows = await query.AsTracking().ToListAsync(ct);
        if (rows.Count == 0)
            return 0;
        foreach (var r in rows)
            set(r);
        await db.SaveChangesAsync(ct);
        return rows.Count;
    }

    /// <summary>Remove cada linha do filtro e grava; devolve o número de linhas removidas.</summary>
    public static async Task<int> DeleteEachAsync<T>(
        this DbContext db,
        IQueryable<T> query,
        CancellationToken ct = default
    )
        where T : class
    {
        var rows = await query.AsTracking().ToListAsync(ct);
        if (rows.Count == 0)
            return 0;
        db.RemoveRange(rows);
        await db.SaveChangesAsync(ct);
        return rows.Count;
    }
}
