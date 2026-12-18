/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fps.Rules;

/// <summary>Mudanças de estado da embarcação (UC-FPS-04): o estado pertence à fase do ciclo de vida (FPS-RF-001.e); só de acréscimo.</summary>
public sealed class VesselStatusChangeRules : EntityRule<VesselStatusChange>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<VesselStatusChange> e,
        CancellationToken ct
    )
    {
        if (
            e.Updating()
            && e.Changed(
                nameof(VesselStatusChange.VscToVssId),
                nameof(VesselStatusChange.VscVslId),
                nameof(VesselStatusChange.VscChangedAt)
            )
        )
            ctx.Fail("PLTR-004", "O histórico de estados da embarcação é só de acréscimo.");
        if (!e.Inserting())
            return;
        var c = e.Entity;
        var v = await ctx.Db.FindAsync<Vessel>([c.VscVslId], ct);
        var st = await ctx.Db.FindAsync<VesselStatus>([c.VscToVssId], ct);
        if (v is not null && st is not null && st.VssVlcId != v.VslVlcId)
            ctx.Fail(
                c.VscFromVssId is null ? "FPS-RF-001.a" : "FPS-RF-001.e",
                c.VscFromVssId is null
                    ? "O estado não pertence à fase do ciclo de vida indicada."
                    : "O estado não é válido na fase atual do ciclo de vida."
            );
    }
}
