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

/// <summary>UC-FPS-05b — ausências do pessoal (fps.EMPLOYEE_ABSENCE, FPS-RF-010); aviso das pescas já escaladas (FPL-012).</summary>
[UseCase("UC-FPS-05b")]
[Owns(typeof(EmployeeAbsence))]
public sealed class AbsenceService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task<(EmployeeAbsence Absence, IReadOnlyList<RuleViolation> Warnings)> AddAsync(
        int employeeId,
        AbsenceInput i,
        CancellationToken ct = default
    )
    {
        var a = new EmployeeAbsence
        {
            EabUid = Guid.CreateVersion7(),
            EabEmpId = employeeId,
            EabAbsenceType = i.AbsenceType,
            EabStartDate = i.StartDate,
            EabEndDate = i.EndDate,
            EabRemarks = i.Remarks,
        };
        Db.EmployeeAbsence.Add(a);
        Db.Changes.Warnings.Clear();
        await SaveAsync(ct);
        return (a, Db.Changes.Warnings.ToList());
    }

    public async Task<bool> RemoveAsync(int employeeId, Guid uid, CancellationToken ct = default)
    {
        var a = await Db.EmployeeAbsence.FirstOrDefaultAsync(
            x => x.EabUid == uid && x.EabEmpId == employeeId && !x.EabIsDeleted,
            ct
        );
        if (a is null)
            return false;
        a.EabIsDeleted = true;
        await SaveAsync(ct);
        return true;
    }
}
