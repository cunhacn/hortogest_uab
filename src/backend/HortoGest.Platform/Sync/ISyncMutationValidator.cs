/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;
using HortoGest.Domain.Shared;
using HortoGest.Platform.Sync.Contracts;

namespace HortoGest.Platform.Sync;

/// <summary>Validação de regras de negócio aplicada a cada mutação recebida (ex.: FPL-013 ao iniciar a pesca).</summary>
public interface ISyncMutationValidator
{
    /// <summary>Pode completar <see cref="SyncValidationContext.After"/> (ex.: valores derivados) e devolve as regras violadas.</summary>
    Task<IReadOnlyList<RuleViolation>> ValidateAsync(
        SyncValidationContext ctx,
        CancellationToken ct
    );

    /// <summary>Efeitos depois de aplicada a mutação (eventos de integração, mudanças de estado derivadas).</summary>
    Task AfterApplyAsync(SyncValidationContext ctx, JsonObject row, CancellationToken ct) =>
        Task.CompletedTask;
}
