/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Ownership;

namespace HortoGest.Modules.Fps.Services;

/// <summary>UC-FPS-05a — ficha do pessoal (fps.EMPLOYEE). As ausências são do <see cref="AbsenceService"/> (UC-FPS-05b).</summary>
[UseCase("UC-FPS-05a")]
[Owns(typeof(Employee))]
public sealed class EmployeeService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task<Employee> AddAsync(Employee e, CancellationToken ct = default)
    {
        Db.Employee.Add(e);
        await SaveAsync(ct);
        return e;
    }
}
