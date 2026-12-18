/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fps.Rules;

/// <summary>Eventos da embarcação: fase do ciclo de vida, dados de manutenção, eventos de bordo e CAPEX da construção.</summary>
public sealed class VesselEventsRules : EntityRule<VesselEvents>
{
    protected override async ValueTask DeriveAsync(
        RuleContext ctx,
        EntityEntry<VesselEvents> e,
        CancellationToken ct
    )
    {
        var x = e.Entity;
        if (
            e.Inserting()
            && (x.VseVlcId == 0 || await ctx.DeviceTypeAsync(ct) == "TABLET")
            && await ctx.Db.FindAsync<Vessel>([x.VseVslId], ct) is { } boat
        )
            x.VseVlcId = boat.VslVlcId;
        // FPL-017: CAPEX concluído na construção soma ao custo da embarcação (na mesma moeda)
        if (
            x.VseStatus == "DONE"
            && e.Changed(nameof(VesselEvents.VseStatus))
            && x.VseCostClass == "CAPEX"
            && (await ctx.Db.FindAsync<VesselLifecycle>([x.VseVlcId], ct))?.VlcCode
                == "CONSTRUCTION"
            && await ctx.Db.FindAsync<Vessel>([x.VseVslId], ct) is { } v
            && (x.VseCurCode is null || v.VslCostCurCode == x.VseCurCode)
        )
        {
            v.VslTotalCost += x.VseCostImpact;
            ctx.MarkByRule(v, "FPL-017");
        }
    }

    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<VesselEvents> e,
        CancellationToken ct
    )
    {
        if (!e.Inserting())
            return;
        var x = e.Entity;
        var type = await ctx.Db.FindAsync<VesselEventsType>([x.VseVetId], ct);
        if (
            type?.VetIsMaintenance == true
            && (
                await ctx.ProjectedAsync(
                    ctx.Db.VesselMaintenanceEvent.Where(m => m.VmeVseUid == x.VseUid),
                    m => m.VmeVseUid == x.VseUid,
                    ct
                )
            ).Count == 0
        )
            ctx.Fail("FPS-RF-008", "Este tipo de evento exige os dados de manutenção.");
        if (
            await ctx.DeviceTypeAsync(ct) == "TABLET"
            && type?.VetCategory is not ("BREAKDOWN" or "INCIDENT")
        )
            ctx.Fail("FPS-RF-001.d", "A bordo só podem ser registadas avarias e incidentes.");
    }
}
