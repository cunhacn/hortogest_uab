/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Fps.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Services;

/// <summary>
/// UC-FPS-09 — iniciar a pesca (ADR-FPS-06): regista a partida (fps.FISHING_DEPARTURE) e as presenças de cada
/// tripulante, incluindo os de última hora (fps.DEPARTURE_ATTENDANCE). Mestre presente, tripulação mínima, lotação e
/// autorização com risco vermelho: regras da gravação (FishingDepartureRules).
/// </summary>
[UseCase("UC-FPS-09")]
[Owns(typeof(FishingDeparture))]
[Owns(typeof(DepartureAttendance))]
public sealed class DepartureService(HortoGestDbContext db) : OwnerService(db)
{
    public sealed record Presence(
        int EmployeeId,
        int? JobCategoryId,
        bool Present,
        string? AbsenceReason,
        bool LastMinute = false
    );

    public Task<FishingDeparture> StartAsync(
        Guid uid,
        StartInput i,
        CancellationToken ct = default
    ) =>
        StartAsync(
            uid,
            i.DepartureAt?.ToUniversalTime() ?? DateTime.UtcNow,
            i.FuelLitres,
            i.EngineHours,
            i.Presences.Select(p => new Presence(p.EmployeeId, null, p.Present, p.AbsenceReason))
                .ToList(),
            i.RiskOverrideReason,
            null,
            ct
        );

    public async Task<FishingDeparture> StartAsync(
        Guid uid,
        DateTime departureAt,
        decimal? fuelLitres,
        decimal? engineHours,
        IReadOnlyList<Presence> presences,
        string? remarks,
        Guid? departureUid,
        CancellationToken ct = default
    )
    {
        var f = await Db.Fishing.FindAsync([uid], ct)
            ?? throw new NotFoundException("Pesca inexistente.");
        var crew = await Db
            .FishingCrew.AsNoTracking()
            .Where(c => c.FscFisUid == uid && !c.FscIsDeleted)
            .ToListAsync(ct);
        var d = new FishingDeparture
        {
            FdpUid = departureUid ?? Guid.CreateVersion7(),
            FdpFisUid = uid,
            FdpActualDepartureAt = departureAt,
            FdpDeparturePorId = f.FisDeparturePorId,
            FdpFuelOnBoardL = fuelLitres,
            FdpEngineHours = engineHours,
            FdpMasterEmpId = f.FisMasterEmpId,
            FdpRemarks = remarks,
        };
        Db.FishingDeparture.Add(d);
        // presenças: os escalados sem indicação ficam presentes; os não escalados são tripulantes de última hora (FPL-011)
        foreach (var c in crew)
        {
            var p = presences.FirstOrDefault(x => x.EmployeeId == c.FscEmpId);
            Db.DepartureAttendance.Add(
                new DepartureAttendance
                {
                    DatUid = Guid.CreateVersion7(),
                    DatFdpUid = d.FdpUid,
                    DatEmpId = c.FscEmpId,
                    DatEjcId = c.FscEjcId,
                    DatPresent = p?.Present ?? true,
                    DatAbsenceReason = p is { Present: false } ? p.AbsenceReason ?? "Faltou" : null,
                }
            );
        }
        foreach (var p in presences.Where(p => crew.All(c => c.FscEmpId != p.EmployeeId)))
        {
            var cat = p.JobCategoryId
                ?? await Db
                    .Employee.Where(e => e.EmpId == p.EmployeeId)
                    .Select(e => (int?)e.EmpEjcId)
                    .FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException($"Empregado {p.EmployeeId} inexistente.");
            Db.DepartureAttendance.Add(
                new DepartureAttendance
                {
                    DatUid = Guid.CreateVersion7(),
                    DatFdpUid = d.FdpUid,
                    DatEmpId = p.EmployeeId,
                    DatEjcId = cat,
                    DatPresent = p.Present,
                    DatLastMinute = true,
                    DatAbsenceReason = p.Present ? null : p.AbsenceReason ?? "Faltou",
                }
            );
        }
        await SaveAsync(ct);
        return d;
    }

    /// <summary>Presença de um tripulante depois da partida (correção a bordo, protocolo v1).</summary>
    public async Task SetPresenceAsync(
        Guid departureUid,
        int employeeId,
        int? jobCategoryId,
        bool present,
        string? absenceReason,
        CancellationToken ct = default
    )
    {
        var a = await Db.DepartureAttendance.FirstOrDefaultAsync(
            x => x.DatFdpUid == departureUid && x.DatEmpId == employeeId && !x.DatIsDeleted,
            ct
        );
        if (a is null)
        {
            var cat = jobCategoryId
                ?? await Db
                    .Employee.Where(e => e.EmpId == employeeId)
                    .Select(e => e.EmpEjcId)
                    .FirstAsync(ct);
            Db.DepartureAttendance.Add(
                a = new DepartureAttendance
                {
                    DatUid = Guid.CreateVersion7(),
                    DatFdpUid = departureUid,
                    DatEmpId = employeeId,
                    DatEjcId = cat,
                    DatLastMinute = true,
                }
            );
        }
        a.DatPresent = present;
        a.DatAbsenceReason = present ? null : absenceReason ?? "Faltou";
        await SaveAsync(ct);
    }
}
