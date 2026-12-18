/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Fps;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Fps.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Services;

/// <summary>UC-FPS-02 — sócios e quotas da embarcação (fps.VESSEL_PARTNERS e histórico; FPS-RF-004, FPL-008/009/018).</summary>
[UseCase("UC-FPS-02")]
[Owns(typeof(VesselPartners))]
[Owns(typeof(VesselPartnersHistory))]
public sealed class VesselPartnerService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task SetSharesAsync(
        int vesselId,
        IReadOnlyList<PartnerShareInput> shares,
        CancellationToken ct = default
    )
    {
        var violations = FishingRules.ShareholdingViolations(
            shares.Select(s => new Shareholding(s.PartnerId, s.SharePercent, true)).ToList()
        );
        if (violations.Count > 0)
            throw new DomainException(violations);
        var current = await Db
            .VesselPartners.Where(p => p.VspVslId == vesselId && p.VspIsActive)
            .ToListAsync(ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        foreach (var c in current.Where(c => shares.All(s => s.PartnerId != c.VspCppId)))
        {
            c.VspIsActive = false;
            c.VspEndDate = today;
        }
        foreach (var s in shares)
        {
            var c = current.FirstOrDefault(x => x.VspCppId == s.PartnerId);
            if (c is null)
                Db.VesselPartners.Add(
                    new VesselPartners
                    {
                        VspVslId = vesselId,
                        VspCppId = s.PartnerId,
                        VspSharePercent = s.SharePercent,
                        VspCapitalAmount = s.CapitalAmount,
                        VspCapitalCurCode = s.CapitalCurrency,
                        VspStartDate = s.StartDate,
                    }
                );
            else
            {
                c.VspSharePercent = s.SharePercent;
                c.VspCapitalAmount = s.CapitalAmount;
                c.VspCapitalCurCode = s.CapitalCurrency;
            }
        }
        await SaveAsync(ct); // a soma de 100 % (FPL-009) e o histórico: regras da gravação (VesselPartnersRules)
    }
}
