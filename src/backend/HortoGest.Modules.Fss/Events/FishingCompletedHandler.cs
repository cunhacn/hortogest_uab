/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json;
using HortoGest.Infrastructure.Data;
using HortoGest.Modules.Fss.Services;
using HortoGest.Platform;

namespace HortoGest.Modules.Fss.Events;

/// <summary>fps.fishing.completed.v1 → lote de desembarque aberto com a estimativa de bordo (FPS-RF-012 → FSS-RF-008).</summary>
public sealed class FishingCompletedHandler(LandingService landings) : IIntegrationEventHandler
{
    public string EventType => "fps.fishing.completed.v1";

    public Task HandleAsync(
        Guid eventId,
        JsonElement data,
        HortoGestDbContext db,
        CancellationToken ct
    ) => landings.CreateFromFishingAsync(data.GetProperty("fisUid").GetGuid(), ct);
}
