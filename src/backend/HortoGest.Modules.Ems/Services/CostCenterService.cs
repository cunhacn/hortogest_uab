/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Ownership;
using Microsoft.EntityFrameworkCore;
using static HortoGest.Modules.Ems.Services.ExpenseService;

namespace HortoGest.Modules.Ems.Services;

/// <summary>UC-EMS-05b — centros de custo (ems.COST_CENTER, EMS-RF-005); cada embarcação tem o seu, criado quando a embarcação é registada (fps.vessel.created.v1).</summary>
[UseCase("UC-EMS-05b")]
[Owns(typeof(CostCenter))]
public sealed class CostCenterService(HortoGestDbContext db) : OwnerService(db)
{
    /// <summary>EMS-RF-005: garante o centro de custo da embarcação (idempotente).</summary>
    public async Task<int> EnsureVesselAsync(int vessel, CancellationToken ct = default)
    {
        if (
            await Db
                .CostCenter.Where(c => c.CctVslId == vessel)
                .Select(c => (int?)c.CctId)
                .FirstOrDefaultAsync(ct) is
            { } id
        )
            return id;
        var name = await Db
            .Vessel.AsNoTracking()
            .Where(v => v.VslId == vessel)
            .Select(v => v.VslName)
            .FirstOrDefaultAsync(ct)
            ?? throw Missing("Embarcação");
        var code = $"VSL-{vessel}";
        if (await Db.CostCenter.AnyAsync(c => c.CctCode == code, ct))
            code = $"VSL-{vessel}-{Guid.NewGuid().ToString("N")[..4]}";
        var cc = new CostCenter
        {
            CctCode = code,
            CctName = $"Embarcação {name}",
            CctCenterType = "VESSEL",
            CctVslId = vessel,
            CctIsActive = true,
        };
        Db.CostCenter.Add(cc);
        await SaveAsync(ct);
        return cc.CctId;
    }
}
