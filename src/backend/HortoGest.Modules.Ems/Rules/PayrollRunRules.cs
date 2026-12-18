/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Ems.Rules;

/// <summary>EMS-RF-007, EMSR-007: um processamento por mês e por pesca, com tabela do IRT e com pessoas a remunerar.</summary>
public sealed class PayrollRunRules : EntityRule<PayrollRun>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<PayrollRun> e,
        CancellationToken ct
    )
    {
        if (!e.Inserting())
            return;
        var r = e.Entity;
        var db = ctx.Db;
        if (!await db.IrtBracket.AnyAsync(b => b.ItbValidFrom <= r.PyrPeriodEnd, ct))
            ctx.Fail("EMS-RF-007", $"Sem tabela do IRT em vigor a {r.PyrPeriodEnd:dd/MM/yyyy}.");
        if (r.PyrRunType == "MONTHLY_SALARY")
        {
            if (
                await db.PayrollRun.AnyAsync(
                    o =>
                        o.PyrId != r.PyrId
                        && o.PyrRunType == "MONTHLY_SALARY"
                        && o.PyrPeriodStart == r.PyrPeriodStart
                        && o.PyrStatus != "CANCELLED",
                    ct
                )
            )
                ctx.Fail(
                    "EMS-RF-007",
                    $"Já existe um processamento de salários de {r.PyrPeriodStart:MM/yyyy}."
                );
            if (
                !await db.Employee.AnyAsync(
                    x =>
                        x.EmpBaseSalary > 0
                        && x.EmpStatus != "TERMINATED"
                        && x.EmpHireDate <= r.PyrPeriodEnd
                        && (
                            x.EmpTerminationDate == null || x.EmpTerminationDate >= r.PyrPeriodStart
                        )
                        && x.EmpEpt.EptPayScheme == "MONTHLY_SALARY",
                    ct
                )
            )
                ctx.Fail("EMS-RF-007", "Não há assalariados ativos no período.");
        }
        if (r.PyrRunType == "CATCH_SHARE")
        {
            var trip = r.PyrFisUid is { } f ? await db.FindAsync<Fishing>([f], ct) : null;
            if (trip is null || await FishingStatusAsync(db, trip.FisUid, ct) != "COMPLETED")
                ctx.Fail("EMS-RF-007", "O quinhão só se calcula para pescas concluídas.");
            if (
                await db.PayrollRun.AnyAsync(
                    o =>
                        o.PyrId != r.PyrId
                        && o.PyrFisUid == r.PyrFisUid
                        && o.PyrStatus != "CANCELLED",
                    ct
                )
            )
                ctx.Fail("EMS-RF-007", $"O quinhão da pesca {trip?.FisCode} já foi processado.");
            if (
                !await db.DepartureAttendance.AnyAsync(
                    a =>
                        a.DatFdpU.FdpFisUid == r.PyrFisUid
                        && a.DatPresent
                        && !a.DatIsDeleted
                        && a.DatEmp.EmpEpt.EptPayScheme == "CATCH_SHARE",
                    ct
                )
            )
                ctx.Fail(
                    "EMS-RF-007",
                    "Não há tripulantes presentes com remuneração à parte nesta pesca."
                );
        }
    }

    private static Task<string?> FishingStatusAsync(
        HortoGestDbContext db,
        Guid fishing,
        CancellationToken ct
    ) =>
        db
            .VwFishingStatus.AsNoTracking()
            .Where(s => s.FisUid == fishing)
            .Select(s => s.Status)
            .FirstOrDefaultAsync(ct);
}
