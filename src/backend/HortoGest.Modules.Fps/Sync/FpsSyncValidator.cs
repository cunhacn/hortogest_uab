/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;
using HortoGest.Domain.Shared;
using HortoGest.Modules.Fps.Services;
using HortoGest.Platform.Sync;
using HortoGest.Platform.Sync.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Sync;

/// <summary>Regras revalidadas em cada mutação vinda do tablet: máquina de estados, FPL-011/013/014/015, eventos de bordo.</summary>
public sealed class FpsSyncValidator(VesselEventService events) : ISyncMutationValidator
{
    /// <summary>
    /// Todas as regras das mutações do tablet correm ao gravar (regras de negócio do FPS): máquina de estados (FPS-STATE), só iniciar ou
    /// finalizar a bordo (PLT-RF-007), início (FPL-013/015), fim (FPL-014), escala (FPL-CREW, FPS-RF-002E, PLT-RF-007) e eventos
    /// de bordo (FPS-RF-001D). Aqui não há validação própria.
    /// </summary>
    public Task<IReadOnlyList<RuleViolation>> ValidateAsync(
        SyncValidationContext ctx,
        CancellationToken ct
    ) => Task.FromResult<IReadOnlyList<RuleViolation>>([]);

    public async Task AfterApplyAsync(
        SyncValidationContext ctx,
        JsonObject row,
        CancellationToken ct
    )
    {
        // FPL-019: avaria registada a bordo altera o estado da embarcação (as pescas planeadas ficam pendentes: FPL-005 derivado)
        if (
            ctx.Table == "VESSEL_EVENTS"
            && ctx.Op == 'I'
            && row["vse_status"]?.GetValue<string>() == "IN_PROGRESS"
            && await ctx
                .Db.VesselEvents.Include(e => e.VseVsl)
                .FirstOrDefaultAsync(
                    e => e.VseUid == Guid.Parse(row["vse_uid"]!.GetValue<string>()),
                    ct
                )
                is { } e
        )
            await events.ApplyEventStatusAsync(e, ct);
    }
}
