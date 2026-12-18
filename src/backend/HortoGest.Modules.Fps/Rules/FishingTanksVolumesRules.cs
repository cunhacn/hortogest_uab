/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fps.Rules;

/// <summary>FPL-020: o volume estimado não excede a capacidade do porão.</summary>
public sealed class FishingTanksVolumesRules : EntityRule<FishingTanksVolumes>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<FishingTanksVolumes> e,
        CancellationToken ct
    )
    {
        if (!e.Writing())
            return;
        if (
            await ctx.Db.FindAsync<VesselTanksDetails>([e.Entity.FtvVtdId], ct) is { } tank
            && e.Entity.FtvEstimatedVolumeM3 > tank.VtdVolumeM3
        )
            ctx.Fail(
                "FPL-020",
                $"Volume estimado ({e.Entity.FtvEstimatedVolumeM3.Normalize()} m³) excede a capacidade do tanque ({tank.VtdVolumeM3.Normalize()} m³)."
            );
    }
}
