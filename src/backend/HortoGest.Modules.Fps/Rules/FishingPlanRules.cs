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

/// <summary>
/// Plano da pesca (UC-FPS-06): datas, elegibilidade ao planear, avisos de risco (FPL-015), escala revalidada quando a
/// janela muda (FPL-003) e alterações só enquanto a pesca está planeada ou pendente (ADR-FPS-03, estado derivado).
/// </summary>
public sealed class FishingPlanRules : EntityRule<Fishing>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<Fishing> e,
        CancellationToken ct
    )
    {
        if (!e.Writing())
            return;
        var f = e.Entity;
        if (f.FisPlannedReturnAt <= f.FisPlannedDepartureAt)
            ctx.Fail("FPS-RF-002.a", "O regresso planeado tem de ser posterior à partida.");
        var planChanged =
            e.Inserting()
            || e.Changed(
                nameof(Fishing.FisVslId),
                nameof(Fishing.FisPlannedDepartureAt),
                nameof(Fishing.FisPlannedReturnAt),
                nameof(Fishing.FisDeparturePorId),
                nameof(Fishing.FisPlannedFiaId),
                nameof(Fishing.FisTargetFshId)
            );
        if (!planChanged)
            return;
        var status = e.Inserting()
            ? FishingRules.Planned
            : await FishingFacts.StatusAsync(ctx.Db, f.FisUid, ct);
        // FPS-RF-002.a: só pescas planeadas ou pendentes podem ser modificadas
        if (status is not (FishingRules.Planned or FishingRules.Pending))
        {
            ctx.Fail("FPS-RF-002.a", "Só pescas planeadas ou pendentes podem ser modificadas.");
            return;
        }
        // FPL-002/006/007/010: elegibilidade ao planear
        if (
            e.Inserting()
            || e.Changed(nameof(Fishing.FisVslId), nameof(Fishing.FisPlannedDepartureAt))
        )
            foreach (
                var v in await FpsChecks.EligibilityAsync(
                    ctx.Db,
                    f.FisVslId,
                    f.FisPlannedDepartureAt,
                    ct
                )
            )
                ctx.Fail(v.RuleId, v.Message);
        // FPL-015: aviso de risco ao planear (o risco não é gravado: VW_FISHING_RISK)
        if (
            e.Inserting()
            || e.Changed(
                nameof(Fishing.FisPlannedFiaId),
                nameof(Fishing.FisPlannedDepartureAt),
                nameof(Fishing.FisPlannedReturnAt)
            )
        )
            foreach (
                var w in FishingRules.RiskWarnings(
                    await FpsChecks.RiskAsync(
                        ctx.Db,
                        f.FisPlannedFiaId,
                        f.FisPlannedDepartureAt,
                        f.FisPlannedReturnAt,
                        ct
                    )
                )
            )
                ctx.Warn(w.RuleId, w.Message);
        // FPL-003: a escala é revalidada quando a janela muda
        if (
            e.Updating()
            && e.Changed(nameof(Fishing.FisPlannedDepartureAt), nameof(Fishing.FisPlannedReturnAt))
        )
        {
            var crew = await ctx.ProjectedAsync(
                ctx.Db.FishingCrew.Where(c => c.FscFisUid == f.FisUid && !c.FscIsDeleted),
                c => c.FscFisUid == f.FisUid && !c.FscIsDeleted,
                ct
            );
            var listed = crew.Select(c => c.FscEmpId).ToList();
            foreach (var c in crew)
            foreach (
                var v in await FpsChecks.CrewMemberAsync(
                    ctx.Db,
                    f.FisUid,
                    f.FisPlannedDepartureAt,
                    f.FisPlannedReturnAt,
                    c.FscEmpId,
                    listed,
                    ct
                )
            )
                ctx.Fail(v.RuleId, v.Message);
        }
        // PLT-RF-007: a bordo não se altera o plano
        if (e.Updating() && await ctx.DeviceTypeAsync(ct) == "TABLET")
            ctx.Fail("PLT-RF-007", "A bordo só se pode iniciar ou finalizar a pesca.");
    }
}
