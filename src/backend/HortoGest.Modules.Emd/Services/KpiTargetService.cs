/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Emd;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Emd.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Emd.Services;

/// <summary>UC-EMD-04b — metas dos indicadores por período, globais ou por embarcação (emd.KPI_TARGET).</summary>
[UseCase("UC-EMD-04b")]
[Owns(typeof(KpiTarget))]
public sealed class KpiTargetService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task<int> SaveAsync(int? id, KpiTargetInput i, CancellationToken ct = default)
    {
        var v = new List<RuleViolation>();
        if (!await Db.KpiDefinition.AnyAsync(k => k.KpiCode == i.KpiCode, ct))
            v.Add(new("EMD-RF-004", $"Indicador {i.KpiCode} inexistente."));
        if (i.PeriodEnd < i.PeriodStart)
            v.Add(new("EMD-RF-004", "O fim do período é anterior ao início."));
        if (
            await Db.KpiTarget.AnyAsync(
                t =>
                    t.KptId != (id ?? 0)
                    && t.KptKpiCode == i.KpiCode
                    && t.KptVslId == i.VesselId
                    && t.KptPeriodStart <= i.PeriodEnd
                    && t.KptPeriodEnd >= i.PeriodStart,
                ct
            )
        )
            v.Add(new("EMD-RF-004", "Já existe uma meta deste indicador para o período."));
        DomainException.ThrowIfAny(v);
        var t = id is { } x
            ? await Db.KpiTarget.FindAsync([x], ct)
                ?? throw new NotFoundException("Meta inexistente.")
            : null;
        if (t is null)
            Db.KpiTarget.Add(t = new KpiTarget());
        t.KptKpiCode = i.KpiCode;
        t.KptVslId = i.VesselId;
        t.KptPeriodStart = i.PeriodStart;
        t.KptPeriodEnd = i.PeriodEnd;
        t.KptTargetValue = i.TargetValue;
        t.KptWarningValue = i.WarningValue;
        t.KptCriticalValue = i.CriticalValue;
        await SaveAsync(ct);
        return t.KptId;
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var t = await Db.KpiTarget.FindAsync([id], ct)
            ?? throw new NotFoundException("Meta inexistente.");
        if (await Db.KpiAlert.AnyAsync(a => a.KalKptId == id, ct))
            throw new DomainException([
                new("EMD-RF-004", "A meta tem alertas: altere-a em vez de a eliminar."),
            ]);
        Db.KpiTarget.Remove(t);
        await SaveAsync(ct);
    }
}
