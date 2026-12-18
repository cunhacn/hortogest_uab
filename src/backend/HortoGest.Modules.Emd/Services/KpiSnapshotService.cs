/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Emd;
using HortoGest.Infrastructure.Ownership;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Emd.Services;

/// <summary>
/// UC-EMD-08 — recálculo diário dos indicadores (tarefa emd.recalc): um instantâneo por indicador, dia e embarcação em
/// emd.KPI_SNAPSHOT, com o valor dos últimos 30 dias até à data (base das séries e dos alertas).
/// </summary>
[UseCase("UC-EMD-08")]
[Owns(typeof(KpiSnapshot))]
public sealed class KpiSnapshotService(HortoGestDbContext db, EmdQueries queries) : OwnerService(db)
{
    public const int WindowDays = 30;

    public async Task<int> RecalcAsync(DateOnly date, CancellationToken ct = default)
    {
        var from = date.AddDays(-(WindowDays - 1));
        var codes = await Db
            .KpiDefinition.AsNoTracking()
            .Where(k => k.KpiIsActive && EmdQueries.Supported.Contains(k.KpiCode))
            .Select(k => k.KpiCode)
            .ToListAsync(ct);
        var vessels = await Db.Vessel.AsNoTracking().Select(v => (int?)v.VslId).ToListAsync(ct);
        var n = 0;
        foreach (var code in codes)
        foreach (var vessel in vessels.Prepend(null))
        {
            if (await queries.ValueAsync(code, from, date, vessel, ct) is not { } value)
                continue;
            var s = await Db.KpiSnapshot.FirstOrDefaultAsync(
                x =>
                    x.KpsKpiCode == code
                    && x.KpsSnapshotDate == date
                    && x.KpsVslId == vessel
                    && x.KpsFshId == null,
                ct
            );
            if (s is null)
                Db.KpiSnapshot.Add(
                    s = new KpiSnapshot
                    {
                        KpsKpiCode = code,
                        KpsSnapshotDate = date,
                        KpsVslId = vessel,
                    }
                );
            s.KpsValue = value;
            s.KpsComputedAt = DateTime.UtcNow;
            n++;
        }
        await SaveAsync(ct);
        return n;
    }
}
