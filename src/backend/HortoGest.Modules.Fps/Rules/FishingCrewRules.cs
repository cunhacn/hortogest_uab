/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Fps;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Rules;
using HortoGest.Modules.Fps.Services;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fps.Rules;

/// <summary>Escala: valores por omissão, tripulante escalável, alterações só antes do início, linhas que não trocam de empregado.</summary>
public sealed class FishingCrewRules : EntityRule<FishingCrew>
{
    protected override async ValueTask DeriveAsync(
        RuleContext ctx,
        EntityEntry<FishingCrew> e,
        CancellationToken ct
    )
    {
        if (!e.Inserting())
            return;
        var c = e.Entity;
        var emp = await ctx.Db.FindAsync<Employee>([c.FscEmpId], ct);
        if (c.FscEjcId == 0 && emp is not null)
            c.FscEjcId = emp.EmpEjcId;
        if (
            c.FscSharePoints is null
            && await ctx.Db.FindAsync<EmployeeJobCategory>([c.FscEjcId], ct) is { } cat
        )
            c.FscSharePoints = cat.EjcDefaultSharePoints;
    }

    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<FishingCrew> e,
        CancellationToken ct
    )
    {
        if (!e.Writing())
            return;
        var c = e.Entity;
        var trip = await ctx.Db.FindAsync<Fishing>([c.FscFisUid], ct);
        if (
            !c.FscIsDeleted
            && e.Changed(
                nameof(FishingCrew.FscEmpId),
                nameof(FishingCrew.FscIsDeleted),
                nameof(FishingCrew.FscEjcId)
            )
            && trip is not null
        )
        {
            var listed = (
                await ctx.ProjectedAsync(
                    ctx.Db.FishingCrew.Where(x => x.FscFisUid == c.FscFisUid && !x.FscIsDeleted),
                    x => x.FscFisUid == c.FscFisUid && !x.FscIsDeleted,
                    ct
                )
            )
                .Select(x => x.FscEmpId)
                .ToList();
            foreach (
                var v in await FpsChecks.CrewMemberAsync(
                    ctx.Db,
                    c.FscFisUid,
                    trip.FisPlannedDepartureAt,
                    trip.FisPlannedReturnAt,
                    c.FscEmpId,
                    listed,
                    ct
                )
            )
                ctx.Fail(v.RuleId, v.Message);
        }
        if (
            (
                e.Inserting()
                || e.Changed(
                    nameof(FishingCrew.FscIsDeleted),
                    nameof(FishingCrew.FscEjcId),
                    nameof(FishingCrew.FscSharePoints),
                    nameof(FishingCrew.FscEmpId)
                )
            )
            && trip is not null
            && await FishingFacts.StatusAsync(ctx.Db, trip.FisUid, ct)
                is not (FishingRules.Planned or FishingRules.Pending)
        )
            ctx.Fail("FPS-RF-002.e", "A tripulação só pode ser alterada antes do início da pesca.");
        if (e.Updating() && e.Changed(nameof(FishingCrew.FscEmpId), nameof(FishingCrew.FscFisUid)))
            ctx.Fail(
                "PLT-RF-007",
                "Não é possível trocar o empregado de uma linha da escala: remova-o e acrescente o novo tripulante."
            );
    }
}
