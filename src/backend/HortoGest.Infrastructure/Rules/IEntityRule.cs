/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Infrastructure.Rules;

/// <summary>Uma regra de negócio executada na gravação (antes eram triggers PL/pgSQL; ADR-041).</summary>
public interface IEntityRule
{
    /// <summary>Tipos de entidade que a regra observa.</summary>
    IReadOnlyCollection<Type> Types { get; }

    /// <summary>
    /// Fase 1 — derivações: completa ou cria dados (históricos, numeração, cascatas). Corre uma vez por entrada e por
    /// gravação; as entradas criadas ou alteradas pelas derivações também passam pelas regras.
    /// </summary>
    ValueTask DeriveAsync(RuleContext ctx, EntityEntry entry, CancellationToken ct) =>
        ValueTask.CompletedTask;

    /// <summary>Fase 2 — validações sobre o estado final da gravação; as violações anulam a gravação inteira.</summary>
    ValueTask ValidateAsync(RuleContext ctx, EntityEntry entry, CancellationToken ct) =>
        ValueTask.CompletedTask;
}
