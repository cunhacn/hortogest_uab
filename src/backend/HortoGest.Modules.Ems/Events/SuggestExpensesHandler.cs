/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json;
using HortoGest.Infrastructure.Data;
using HortoGest.Modules.Ems.Services;
using HortoGest.Platform;

namespace HortoGest.Modules.Ems.Events;

/// <summary>Reage a eventos do FPS criando as despesas sugeridas (idempotente: a varredura só cria o que falta).</summary>
public sealed class SuggestExpensesHandler(string eventType, ExpenseAutomation auto)
    : IIntegrationEventHandler
{
    public string EventType => eventType;

    public Task HandleAsync(
        Guid eventId,
        JsonElement data,
        HortoGestDbContext db,
        CancellationToken ct
    ) => auto.SweepAsync(ct);
}
