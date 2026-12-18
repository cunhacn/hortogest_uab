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
/// Fim (UC-FPS-11): um por pesca, só de uma pesca em curso (FPS-STATE), leitura final de gasóleo, produção registada e
/// regresso depois da partida (FPL-014).
/// </summary>
public sealed class FishingCompletionRules : EntityRule<FishingCompletion>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<FishingCompletion> e,
        CancellationToken ct
    )
    {
        if (e.Deleting())
        {
            ctx.Fail("PLTR-004", "O fim da pesca não pode ser eliminado.");
            return;
        }
        if (!e.Inserting())
            return;
        var c = e.Entity;
        var s = await FishingFacts.OfAsync(ctx.Db, c.FcmFisUid, ct);
        var ends = (
            await ctx.ProjectedAsync(
                ctx.Db.FishingCompletion.Where(x => x.FcmFisUid == c.FcmFisUid && !x.FcmIsDeleted),
                x => x.FcmFisUid == c.FcmFisUid && !x.FcmIsDeleted,
                ct
            )
        ).Count;
        if (s.Departure is null || s.Cancellation is not null || ends > 1)
        {
            ctx.Fail("FPS-STATE", "Só pescas em curso podem ser finalizadas.");
            return;
        }
        var fis = c.FcmFisUid;
        var fuel = c.FcmFuelLeftL
            ?? (
                await ctx.ProjectedAsync(
                    ctx.Db.FishingDetails.Where(d =>
                        d.FsdFisUid == fis
                        && !d.FsdIsDeleted
                        && (d.FsdPhase == "ARRIVAL" || d.FsdPhase == "LANDING")
                    ),
                    d =>
                        d.FsdFisUid == fis
                        && !d.FsdIsDeleted
                        && d.FsdPhase is "ARRIVAL" or "LANDING",
                    ct
                )
            )
                .OrderBy(d => d.FsdRecordedAt)
                .LastOrDefault()
                ?.FsdFuelLevelL;
        var production =
            (
                await ctx.ProjectedAsync(
                    ctx.Db.FishingTanksVolumes.Where(t => t.FtvFisUid == fis && !t.FtvIsDeleted),
                    t => t.FtvFisUid == fis && !t.FtvIsDeleted,
                    ct
                )
            ).Count > 0
            || (
                await ctx.ProjectedAsync(
                    ctx.Db.FishingOperation.Where(o => o.FopFisUid == fis && !o.FopIsDeleted),
                    o => o.FopFisUid == fis && !o.FopIsDeleted,
                    ct
                )
            ).Count > 0;
        foreach (
            var v in FishingRules.FinishViolations(
                fuel,
                production,
                s.Departure.FdpActualDepartureAt,
                c.FcmActualReturnAt
            )
        )
            ctx.Fail(v.RuleId, v.Message);
    }
}
