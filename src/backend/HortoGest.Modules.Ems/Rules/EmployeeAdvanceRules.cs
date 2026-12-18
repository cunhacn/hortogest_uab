/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Ems.Rules;

/// <summary>EMS-RF-008: adiantamento de montante positivo a um empregado não cessado.</summary>
public sealed class EmployeeAdvanceRules : EntityRule<EmployeeAdvance>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<EmployeeAdvance> e,
        CancellationToken ct
    )
    {
        if (!e.Inserting())
            return;
        if (e.Entity.EadAmount <= 0)
            ctx.Fail("EMS-RF-008", "O montante tem de ser positivo.");
        if (
            (await ctx.Db.FindAsync<Employee>([e.Entity.EadEmpId], ct)) is not { } emp
            || emp.EmpStatus == "TERMINATED"
        )
            ctx.Fail("EMS-RF-008", "Empregado inexistente ou cessado.");
    }
}
