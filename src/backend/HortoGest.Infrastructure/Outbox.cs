/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure;

/// <summary>Escrita de eventos de integração (Transactional Outbox, ADR-012) no formato CloudEvents 1.0.</summary>
public static class Outbox
{
    public static void Publish(HortoGestDbContext db, string module, string type, object data)
    {
        var id = Guid.CreateVersion7();
        var envelope = new Dictionary<string, object?>
        {
            ["specversion"] = "1.0",
            ["id"] = id,
            ["source"] = $"/hortogest/{module.ToLowerInvariant()}",
            ["type"] = type,
            ["time"] = DateTime.UtcNow,
            ["datacontenttype"] = "application/json",
            ["data"] = data,
        };
        db.OutboxMessage.Add(
            new OutboxMessage
            {
                ObxId = id,
                ObxSourceModule = module,
                ObxEventType = type,
                ObxPayload = JsonSerializer.Serialize(envelope),
                ObxOccurredAt = DateTime.UtcNow,
            }
        );
    }
}
