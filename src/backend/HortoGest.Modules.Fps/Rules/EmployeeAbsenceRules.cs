/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Fps;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fps.Rules;

/// <summary>Ausências: período válido (FPS-RF-010) e aviso das pescas já escaladas no período (FPL-012).</summary>
public sealed class EmployeeAbsenceRules : EntityRule<EmployeeAbsence>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<EmployeeAbsence> e,
        CancellationToken ct
    )
    {
        if (!e.Writing())
            return;
        var a = e.Entity;
        if (a.EabEndDate < a.EabStartDate)
            ctx.Fail("FPS-RF-010", "A data de fim é anterior à de início.");
        if (!e.Inserting())
            return;
        var trips = (
            await ctx.ProjectedAsync(
                ctx.Db.FishingCrew.Where(c => c.FscEmpId == a.EabEmpId && !c.FscIsDeleted),
                c => c.FscEmpId == a.EabEmpId && !c.FscIsDeleted,
                ct
            )
        )
            .Select(c => c.FscFisUid)
            .Distinct()
            .ToList();
        if (trips.Count == 0)
            return;
        foreach (
            var f in await ctx.ProjectedAsync(
                ctx.Db.Fishing.Where(f => trips.Contains(f.FisUid)),
                f => trips.Contains(f.FisUid),
                ct
            )
        )
            if (
                await Services.FishingFacts.StatusAsync(ctx.Db, f.FisUid, ct)
                    is not (FishingRules.Cancelled or FishingRules.Completed)
                && DateOnly.FromDateTime(f.FisPlannedDepartureAt) <= a.EabEndDate
                && DateOnly.FromDateTime(f.FisPlannedReturnAt) >= a.EabStartDate
            )
                ctx.Warn(
                    "FPL-012",
                    $"O empregado está escalado na pesca {f.FisCode}; reveja a escala."
                );
    }
}
