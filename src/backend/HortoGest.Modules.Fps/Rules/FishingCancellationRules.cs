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

/// <summary>Cancelamento (UC-FPS-12): só de pescas planeadas ou pendentes (FPS-STATE), com motivo; é definitivo.</summary>
public sealed class FishingCancellationRules : EntityRule<FishingCancellation>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<FishingCancellation> e,
        CancellationToken ct
    )
    {
        if (
            e.Deleting()
            || (
                e.Updating()
                && e.Changed(
                    nameof(FishingCancellation.FcnFisUid),
                    nameof(FishingCancellation.FcnIsDeleted)
                )
            )
        )
        {
            ctx.Fail("PLTR-004", "Um cancelamento não pode ser desfeito.");
            return;
        }
        if (!e.Inserting())
            return;
        var c = e.Entity;
        var s = await FishingFacts.OfAsync(ctx.Db, c.FcnFisUid, ct);
        var count = (
            await ctx.ProjectedAsync(
                ctx.Db.FishingCancellation.Where(x =>
                    x.FcnFisUid == c.FcnFisUid && !x.FcnIsDeleted
                ),
                x => x.FcnFisUid == c.FcnFisUid && !x.FcnIsDeleted,
                ct
            )
        ).Count;
        if (s.Departure is not null || count > 1)
            ctx.Fail(
                "FPS-STATE",
                $"Uma pesca no estado {(s.Completion is not null ? FishingRules.Completed : count > 1 ? FishingRules.Cancelled : FishingRules.InProgress)} não pode ser cancelada."
            );
        if (string.IsNullOrWhiteSpace(c.FcnReasonCode))
            ctx.Fail("FPS-RF-002.f", "Indique o motivo do cancelamento.");
        if (await ctx.DeviceTypeAsync(ct) == "TABLET")
            ctx.Fail("PLT-RF-007", "A bordo só se pode iniciar ou finalizar a pesca.");
    }
}
