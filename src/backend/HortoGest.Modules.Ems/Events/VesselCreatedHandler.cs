/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json;
using HortoGest.Infrastructure.Data;
using HortoGest.Modules.Ems.Services;
using HortoGest.Platform;

namespace HortoGest.Modules.Ems.Events;

/// <summary>fps.vessel.created.v1 → centro de custo da embarcação (EMS-RF-005), criado pelo <see cref="CostCenterService"/> (UC-EMS-05b).</summary>
public sealed class VesselCreatedHandler(CostCenterService costCenters) : IIntegrationEventHandler
{
    public string EventType => "fps.vessel.created.v1";

    public async Task HandleAsync(
        Guid eventId,
        JsonElement data,
        HortoGestDbContext db,
        CancellationToken ct
    ) => await costCenters.EnsureVesselAsync(data.GetProperty("vesselId").GetInt32(), ct);
}
