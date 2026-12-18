/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;
using HortoGest.Domain.Fps;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Modules.Fps.Services;
using HortoGest.Platform.Sync;
using HortoGest.Platform.Sync.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Sync;

/// <summary>
/// Protocolo v1 (ADR-054, temporário): as presenças e os tripulantes de última hora que o tablet antigo grava na escala
/// ficam na caixa de entrada e são convertidos em DEPARTURE_ATTENDANCE quando a partida chega (<see cref="FishingV1Handler"/>);
/// depois da partida, atualizam diretamente as presenças. A escala planeada não é alterada a bordo (UC-FPS-08).
/// </summary>
public sealed class FishingCrewV1Handler(HortoGestDbContext db, DepartureService departures)
    : ISyncCommandHandler
{
    public string DeviceType => "TABLET";
    public string Table => "FISHING_CREW";

    public async Task<MutationResult> HandleAsync(
        Device device,
        SyncMutation m,
        CancellationToken ct
    )
    {
        var crew = await db
            .FishingCrew.AsNoTracking()
            .FirstOrDefaultAsync(c => c.FscUid.ToString() == m.Key, ct);
        var fisText = crew?.FscFisUid.ToString() ?? m.Changed["fsc_fis_uid"]?.ToString();
        if (
            !Guid.TryParse(fisText, out var fis)
            || await FpsSyncResults.OwnFishingAsync(db, device, fis, ct) is null
        )
            return FpsSyncResults.Reject(
                m,
                "PLTR-003",
                "O registo não pertence à embarcação deste dispositivo."
            );
        var state = await FishingFacts.OfAsync(db, fis, ct);
        if (state.Status is not (FishingRules.Planned or FishingRules.InProgress))
            return FpsSyncResults.Reject(
                m,
                "FPS-RF-002.e",
                "A tripulação só pode ser alterada antes do início da pesca."
            );
        if (
            state.Departure is { } d
            && m.Changed["fsc_present"] is { } present
            && present.GetValueKind() != System.Text.Json.JsonValueKind.Null
        )
        {
            var emp = crew?.FscEmpId ?? FpsSyncResults.Int(m.Changed["fsc_emp_id"]) ?? 0;
            await departures.SetPresenceAsync(
                d.FdpUid,
                emp,
                crew?.FscEjcId ?? FpsSyncResults.Int(m.Changed["fsc_ejc_id"]),
                present.GetValue<bool>(),
                m.Changed["fsc_absence_reason"]?.ToString(),
                ct
            );
        }
        // a linha da escala devolvida ao tablet é a atual (decorada com as presenças: FishingCrewRowDecorator)
        var row = crew is null
            ? null
            : new JsonObject
            {
                ["fsc_uid"] = crew.FscUid.ToString(),
                ["fsc_fis_uid"] = crew.FscFisUid.ToString(),
                ["fsc_emp_id"] = crew.FscEmpId,
                ["fsc_ejc_id"] = crew.FscEjcId,
                ["fsc_share_points"] = crew.FscSharePoints,
                ["fsc_is_deleted"] = crew.FscIsDeleted,
                ["fsc_row_version"] = crew.FscRowVersion,
            };
        return new(m.MutationUid, "APPLIED", crew?.FscRowVersion, row, [], []);
    }
}
