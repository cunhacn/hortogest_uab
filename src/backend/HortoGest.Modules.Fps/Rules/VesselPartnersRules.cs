/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fps.Rules;

/// <summary>Sócios: histórico de entradas, ajustes e saídas (FPL-018) e quotas ativas a somar 100 % (FPL-009).</summary>
public sealed class VesselPartnersRules : EntityRule<VesselPartners>
{
    protected override ValueTask DeriveAsync(
        RuleContext ctx,
        EntityEntry<VesselPartners> e,
        CancellationToken ct
    )
    {
        var p = e.Entity;
        if (e.Inserting())
            ctx.Db.VesselPartnersHistory.Add(
                new VesselPartnersHistory
                {
                    VphVslId = p.VspVslId,
                    VphCppId = p.VspCppId,
                    VphChangeType = "ENTRY",
                    VphEffectiveDate = p.VspStartDate,
                    VphOldPercent = 0,
                    VphNewPercent = p.VspSharePercent,
                    VphAmount = p.VspCapitalAmount,
                    VphCurCode = p.VspCapitalCurCode,
                }
            );
        else if (
            e.Updating()
            && e.Changed(nameof(VesselPartners.VspSharePercent), nameof(VesselPartners.VspIsActive))
        )
            ctx.Db.VesselPartnersHistory.Add(
                new VesselPartnersHistory
                {
                    VphVslId = p.VspVslId,
                    VphCppId = p.VspCppId,
                    VphChangeType = p.VspIsActive ? "ADJUSTMENT" : "EXIT",
                    VphEffectiveDate = p.VspEndDate ?? ctx.Today,
                    VphOldPercent = e.Old<decimal>(nameof(VesselPartners.VspSharePercent)),
                    VphNewPercent = p.VspIsActive ? p.VspSharePercent : 0,
                }
            );
        return ValueTask.CompletedTask;
    }

    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<VesselPartners> e,
        CancellationToken ct
    )
    {
        var vessel = e.Deleting() ? e.Old<int>(nameof(VesselPartners.VspVslId)) : e.Entity.VspVslId;
        if (!ctx.Items.TryAdd(("FPL-009", vessel), true))
            return; // uma vez por embarcação em cada gravação
        var active = await ctx.ProjectedAsync(
            ctx.Db.VesselPartners.Where(x => x.VspVslId == vessel && x.VspIsActive),
            x => x.VspVslId == vessel && x.VspIsActive,
            ct
        );
        var total = Math.Round(active.Sum(x => x.VspSharePercent), 4);
        if (active.Count > 0 && total != 100)
            ctx.Fail(
                "FPL-009",
                $"A soma das quotas ativas da embarcação {vessel} é {total.Normalize()} (deve ser 100)."
            );
        if (active.Select(x => x.VspCppId).Distinct().Count() != active.Count)
            ctx.Fail(
                "FPL-009",
                "O mesmo sócio aparece mais do que uma vez com quota ativa na embarcação."
            );
    }
}
