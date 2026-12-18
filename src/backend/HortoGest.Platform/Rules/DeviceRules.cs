/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Platform.Rules;

/// <summary>PLT-RF-003: tipos de dispositivo.</summary>
public sealed class DeviceRules : EntityRule<Device>
{
    protected override ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<Device> e,
        CancellationToken ct
    )
    {
        if (
            e.State is EntityState.Added or EntityState.Modified
            && e.Entity.DevDeviceType is not ("POS" or "TABLET" or "PHONE" or "DESKTOP")
        )
            ctx.Fail("PLT-RF-003", "Tipo de dispositivo inválido.");
        return ValueTask.CompletedTask;
    }
}
