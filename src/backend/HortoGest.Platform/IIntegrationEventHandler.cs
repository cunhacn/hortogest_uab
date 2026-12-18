/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json;
using HortoGest.Infrastructure.Data;

namespace HortoGest.Platform;

/// <summary>Consumidor de um evento de integração (CloudEvents <c>type</c>, ex.: <c>fps.fishing.completed.v1</c>). Deve ser idempotente.</summary>
public interface IIntegrationEventHandler
{
    string EventType { get; }
    Task HandleAsync(Guid eventId, JsonElement data, HortoGestDbContext db, CancellationToken ct);
}
