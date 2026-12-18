/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fps.Rules;

/// <summary>Embarcação: histórico do ciclo de vida, ciclo sequencial e identificação. O estado é um facto do UC-FPS-04 (VesselStatusChangeRules).</summary>
public sealed class VesselRules : EntityRule<Vessel>
{
    protected override async ValueTask DeriveAsync(
        RuleContext ctx,
        EntityEntry<Vessel> e,
        CancellationToken ct
    )
    {
        if (!e.Updating())
            return;
        var v = e.Entity;
        // FPL-016-H: histórico do ciclo de vida
        if (e.Changed(nameof(Vessel.VslVlcId)))
            ctx.Db.VesselLifecycleChange.Add(
                new VesselLifecycleChange
                {
                    VlccVslId = v.VslId,
                    VlccFromVlcId = e.Old<int>(nameof(Vessel.VslVlcId)),
                    VlccToVlcId = v.VslVlcId,
                    VlccReason = ctx.Changes.Reason,
                    VlccChangedAt = ctx.Now,
                }
            );
    }

    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<Vessel> e,
        CancellationToken ct
    )
    {
        if (!e.Writing())
            return;
        var v = e.Entity;
        if (e.Updating() && e.Changed(nameof(Vessel.VslVlcId)))
        {
            var oldVlc = e.Old<int>(nameof(Vessel.VslVlcId));
            var from = (await ctx.Db.FindAsync<VesselLifecycle>([oldVlc], ct))?.VlcSeq ?? 0;
            var to = (await ctx.Db.FindAsync<VesselLifecycle>([v.VslVlcId], ct))?.VlcSeq ?? 0;
            if (to != from + 1)
                ctx.Fail("FPL-016", $"Transição de ciclo de vida inválida ({from} → {to}).");
            var events = await ctx.ProjectedAsync(
                ctx.Db.VesselEvents.Where(x =>
                    x.VseVslId == v.VslId && x.VseVlcId == oldVlc && !x.VseIsDeleted
                ),
                x => x.VseVslId == v.VslId && x.VseVlcId == oldVlc && !x.VseIsDeleted,
                ct
            );
            if (events.Count == 0)
                ctx.Fail(
                    "FPL-001",
                    "A embarcação precisa de pelo menos um evento na fase atual antes de transitar."
                );
        }
        // FPS-RF-001.a: identificação e dimensões
        if (
            e.Changed(
                nameof(Vessel.VslImoNo),
                nameof(Vessel.VslMmsi),
                nameof(Vessel.VslName),
                nameof(Vessel.VslRegistrationNo),
                nameof(Vessel.VslLengthOverallM),
                nameof(Vessel.VslBreadthM)
            )
        )
        {
            if (v.VslImoNo is { Length: > 0 } imo && !Identifiers.IsValidImo(imo))
                ctx.Fail("FPS-RF-001.a", "Número IMO inválido (dígito de controlo).");
            if (
                v.VslMmsi is { Length: > 0 } mmsi
                && !(mmsi.Length == 9 && mmsi.All(char.IsAsciiDigit))
            )
                ctx.Fail("FPS-RF-001.a", "O MMSI tem 9 dígitos.");
            if (
                string.IsNullOrWhiteSpace(v.VslName)
                || string.IsNullOrWhiteSpace(v.VslRegistrationNo)
            )
                ctx.Fail("FPS-RF-001.a", "Nome e matrícula são obrigatórios.");
            if (v.VslLengthOverallM <= 0 || v.VslBreadthM <= 0)
                ctx.Fail("FPS-RF-001.a", "As dimensões têm de ser positivas.");
        }
    }
}
