/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fps.Rules;

/// <summary>FPS-RF-003: contacto e datas do contrato.</summary>
public sealed class EmployeeRules : EntityRule<Employee>
{
    protected override ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<Employee> e,
        CancellationToken ct
    )
    {
        if (!e.Writing())
            return ValueTask.CompletedTask;
        var x = e.Entity;
        if (x.EmpPhone is { Length: > 0 } p && !Identifiers.IsE164(p))
            ctx.Fail("FPS-RF-003", "Telefone em formato internacional (ex.: +244923000000).");
        if (x.EmpTerminationDate is { } end && end < x.EmpHireDate)
            ctx.Fail("FPS-RF-003", "A data de cessação é anterior à admissão.");
        if (x.EmpStatus == "TERMINATED" && x.EmpTerminationDate is null)
            ctx.Fail("FPS-RF-003", "Indique a data de cessação.");
        return ValueTask.CompletedTask;
    }
}
