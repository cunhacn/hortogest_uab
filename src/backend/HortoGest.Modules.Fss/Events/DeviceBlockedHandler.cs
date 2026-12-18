/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json;
using HortoGest.Infrastructure.Data;
using HortoGest.Modules.Fss.Services;
using HortoGest.Platform;

namespace HortoGest.Modules.Fss.Events;

/// <summary>plt.device.blocked.v1 → as séries de faturação do POS bloqueado deixam de poder ser usadas (PLTR-003, UC-FSS-11b).</summary>
public sealed class DeviceBlockedHandler(SeriesService series) : IIntegrationEventHandler
{
    public string EventType => "plt.device.blocked.v1";

    public Task HandleAsync(
        Guid eventId,
        JsonElement data,
        HortoGestDbContext db,
        CancellationToken ct
    ) => series.CloseDeviceSeriesAsync(data.GetProperty("deviceId").GetGuid(), ct);
}
