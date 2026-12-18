/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fps.Rules;

/// <summary>Licenças e certificados: validade (FPS-RF-007).</summary>
public sealed class VesselCertificateRules : EntityRule<VesselCertificate>
{
    protected override ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<VesselCertificate> e,
        CancellationToken ct
    )
    {
        if (e.Writing() && e.Entity.VceValidTo < e.Entity.VceValidFrom)
            ctx.Fail("FPS-RF-007", "A data de fim da validade é anterior ao início.");
        return ValueTask.CompletedTask;
    }
}
