/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Modules.Fps.Services;
using HortoGest.Platform.Data;
using HortoGest.Platform.Sync;
using HortoGest.Platform.Sync.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Sync;

/// <summary>
/// v2 (ADR-054, ADR-PLT-05): partida registada a bordo — inserção em FISHING_DEPARTURE com as presenças no campo
/// "attendance" ([{emp_id, ejc_id, present, absence_reason}]); entregue ao <see cref="DepartureService"/> (UC-FPS-09).
/// </summary>
public sealed class DepartureSyncHandler(
    HortoGestDbContext db,
    DepartureService departures,
    GenericRows rows,
    TableCatalog catalog
) : ISyncCommandHandler
{
    public string DeviceType => "TABLET";
    public string Table => "FISHING_DEPARTURE";

    public async Task<MutationResult> HandleAsync(
        Device device,
        SyncMutation m,
        CancellationToken ct
    )
    {
        if (m.Op != 'I')
            return FpsSyncResults.Reject(m, "PLT-RF-007", "A partida só é registada (inserção).");
        var key = Guid.Parse(m.Key);
        if (await db.FishingDeparture.AnyAsync(d => d.FdpUid == key, ct))
            return await FpsSyncResults.AppliedAsync(m, rows, catalog, Table, m.Key, ct);
        var c = m.Changed;
        if (
            !Guid.TryParse(c["fdp_fis_uid"]?.ToString(), out var fis)
            || await FpsSyncResults.OwnFishingAsync(db, device, fis, ct) is null
        )
            return FpsSyncResults.Reject(
                m,
                "PLTR-003",
                "A pesca não pertence à embarcação deste dispositivo."
            );
        var presences = (c["attendance"] as JsonArray ?? [])
            .OfType<JsonObject>()
            .Select(a => new DepartureService.Presence(
                a["emp_id"]!.GetValue<int>(),
                FpsSyncResults.Int(a["ejc_id"]),
                a["present"]?.GetValue<bool>() ?? true,
                a["absence_reason"]?.ToString()
            ))
            .ToList();
        await departures.StartAsync(
            fis,
            FpsSyncResults.Date(c["fdp_actual_departure_at"]) ?? m.ClientAt.ToUniversalTime(),
            FpsSyncResults.Dec(c["fdp_fuel_on_board_l"]),
            FpsSyncResults.Dec(c["fdp_engine_hours"]),
            presences,
            c["fdp_remarks"]?.ToString(),
            key,
            ct
        );
        return await FpsSyncResults.AppliedAsync(m, rows, catalog, Table, m.Key, ct);
    }
}
