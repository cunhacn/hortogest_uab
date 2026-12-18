/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Platform.Sync;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Sync;

/// <summary>Dados de referência para a app de bordo: embarcação, tanques, tripulação, espécies, artes, zonas, parâmetros.</summary>
public sealed class FpsTabletReference : ISyncReferenceProvider
{
    public string DeviceType => "TABLET";

    public async Task<Dictionary<string, object>> GetAsync(
        HortoGestDbContext db,
        Device device,
        CancellationToken ct
    )
    {
        var vid = device.DevAssignedVslId;
        return new Dictionary<string, object>
        {
            ["vessel"] = (object?)
                await db
                    .Vessel.AsNoTracking()
                    .Where(v => v.VslId == vid)
                    .Select(v => new
                    {
                        id = v.VslId,
                        name = v.VslName,
                        registrationNo = v.VslRegistrationNo,
                        crewCapacity = v.VslCrewCapacity,
                        mainGearId = v.VslMainFgtId,
                        lifecycleId = v.VslVlcId,
                    })
                    .FirstOrDefaultAsync(ct)
                ?? new { },
            ["tanks"] = await db
                .VesselTanksDetails.AsNoTracking()
                .Where(t => t.VtdVslId == vid && t.VtdIsActive && t.VtdTankType == "FISH_HOLD")
                .OrderBy(t => t.VtdName)
                .Select(t => new
                {
                    id = t.VtdId,
                    name = t.VtdName,
                    volumeM3 = t.VtdVolumeM3,
                    kgPerM3 = t.VtdKgPerM3,
                    preservation = t.VtdPreservation,
                })
                .ToListAsync(ct),
            ["employees"] = await db
                .Employee.AsNoTracking()
                .Where(e => e.EmpStatus == "ACTIVE" && e.EmpEjc.EjcIsCrew)
                .OrderBy(e => e.EmpFullName)
                .Select(e => new
                {
                    id = e.EmpId,
                    name = e.EmpFullName,
                    shortName = e.EmpShortName,
                    jobCategoryId = e.EmpEjcId,
                    canBeMaster = e.EmpEjc.EjcCanBeMaster,
                })
                .ToListAsync(ct),
            ["jobCategories"] = await db
                .EmployeeJobCategory.AsNoTracking()
                .Select(c => new
                {
                    id = c.EjcId,
                    name = c.EjcName,
                    canBeMaster = c.EjcCanBeMaster,
                })
                .ToListAsync(ct),
            ["fish"] = await db
                .Fish.AsNoTracking()
                .Where(f => f.FshIsActive)
                .OrderBy(f => f.FshNamePt)
                .Select(f => new
                {
                    id = f.FshId,
                    name = f.FshNamePt,
                    localName = f.FshLocalName,
                })
                .ToListAsync(ct),
            ["gearTypes"] = await db
                .FishingGearType.AsNoTracking()
                .Where(g => g.FgtIsActive)
                .Select(g => new
                {
                    id = g.FgtId,
                    code = g.FgtIsscfgCode,
                    name = g.FgtNamePt,
                })
                .ToListAsync(ct),
            ["areas"] = await db
                .FishingArea.AsNoTracking()
                .Where(a => a.FiaIsActive)
                .Select(a => new
                {
                    id = a.FiaId,
                    name = a.FiaName,
                    lat = a.FiaCenterLat,
                    lon = a.FiaCenterLon,
                })
                .ToListAsync(ct),
            ["ports"] = await db
                .Port.AsNoTracking()
                .Where(p => p.PorIsActive)
                .Select(p => new { id = p.PorId, name = p.PorName })
                .ToListAsync(ct),
            ["eventTypes"] = await db
                .VesselEventsType.AsNoTracking()
                .Where(t =>
                    t.VetIsActive && (t.VetCategory == "BREAKDOWN" || t.VetCategory == "INCIDENT")
                )
                .Select(t => new
                {
                    id = t.VetId,
                    name = t.VetName,
                    category = t.VetCategory,
                })
                .ToListAsync(ct),
            ["boats"] = await db
                .Boats.AsNoTracking()
                .Where(b => b.BtsIsActive)
                .Select(b => new { id = b.BtsId, name = b.BtsName })
                .ToListAsync(ct),
            ["parameters"] = await db
                .SystemParameter.AsNoTracking()
                .Where(p => p.ParModule == "FPS" || p.ParModule == "PLT")
                .ToDictionaryAsync(p => p.ParCode, p => p.ParValue, ct),
        };
    }
}
