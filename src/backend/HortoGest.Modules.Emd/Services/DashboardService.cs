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

/// <summary>UC-EMD-05 — painéis pessoais ou partilhados (emd.DASHBOARD, com os elementos DASHBOARD_WIDGET como parte).</summary>
[UseCase("UC-EMD-05")]
[Owns(typeof(Dashboard))]
[OwnsPart(typeof(DashboardWidget), typeof(Dashboard))]
public sealed class DashboardService(HortoGestDbContext db) : OwnerService(db)
{
    private static readonly string[] Visuals = ["STAT", "LINE", "BAR", "TABLE", "GAUGE", "MAP"];

    public async Task<int> SaveAsync(
        int? id,
        DashboardInput i,
        Guid user,
        CancellationToken ct = default
    )
    {
        var v = new List<RuleViolation>();
        if (string.IsNullOrWhiteSpace(i.Name))
            v.Add(new("EMD-RF-005", "Indique o nome do painel."));
        var codes = await Db.KpiDefinition.AsNoTracking().Select(k => k.KpiCode).ToListAsync(ct);
        foreach (var x in i.Widgets)
        {
            if (!codes.Contains(x.KpiCode))
                v.Add(new("EMD-RF-005", $"Indicador {x.KpiCode} inexistente."));
            if (!Visuals.Contains(x.Visual))
                v.Add(new("EMD-RF-005", $"Forma de apresentação {x.Visual} inválida."));
        }
        DomainException.ThrowIfAny(v);
        var d = id is { } n
            ? await Db
                .Dashboard.Include(x => x.DashboardWidget)
                .FirstOrDefaultAsync(x => x.DshId == n, ct)
                ?? throw new NotFoundException("Painel inexistente.")
            : null;
        if (d is not null && d.DshOwnerUsrId != user)
            throw new DomainException([new("EMD-RF-005", "Só o autor altera o painel.")]);
        if (d is null)
            Db.Dashboard.Add(d = new Dashboard { DshOwnerUsrId = user });
        else
            Db.DashboardWidget.RemoveRange(d.DashboardWidget);
        d.DshName = i.Name.Trim();
        d.DshIsShared = i.IsShared;
        d.DshIsDefault = i.IsDefault;
        foreach (var x in i.Widgets)
            d.DashboardWidget.Add(
                new DashboardWidget
                {
                    DswKpiCode = x.KpiCode,
                    DswVisual = x.Visual,
                    DswLayout = x.Layout,
                    DswFilters = x.Filters,
                }
            );
        await SaveAsync(ct);
        return d.DshId;
    }

    public async Task DeleteAsync(int id, Guid user, CancellationToken ct = default)
    {
        var d = await Db
            .Dashboard.Include(x => x.DashboardWidget)
            .FirstOrDefaultAsync(x => x.DshId == id, ct)
            ?? throw new NotFoundException("Painel inexistente.");
        if (d.DshOwnerUsrId != user)
            throw new DomainException([new("EMD-RF-005", "Só o autor elimina o painel.")]);
        Db.DashboardWidget.RemoveRange(d.DashboardWidget);
        Db.Dashboard.Remove(d);
        await SaveAsync(ct);
    }
}
