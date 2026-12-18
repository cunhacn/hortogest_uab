/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;
using HortoGest.Domain.Fps;
using HortoGest.Infrastructure.Data;
using HortoGest.Modules.Fps.Services;
using HortoGest.Platform.Data;
using HortoGest.Platform.Sync;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Sync;

/// <summary>
/// Protocolo v1 (ADR-054): acrescenta às pescas enviadas ao tablet o estado e os dados da execução que passaram a factos
/// (fis_status, partida e regresso efetivos, porto de desembarque, motivo de pendência e de cancelamento, risco).
/// </summary>
public sealed class FishingRowDecorator(EligibilityService eligibility) : ISyncRowDecorator
{
    public string Table => "FISHING";

    public async Task DecorateAsync(
        HortoGestDbContext db,
        IReadOnlyList<JsonObject> rows,
        CancellationToken ct
    )
    {
        var keys = rows.Select(r =>
                Guid.TryParse(r["fis_uid"]?.ToString(), out var g) ? g : Guid.Empty
            )
            .ToList();
        var states = await db
            .VwFishingStatus.AsNoTracking()
            .Where(s => keys.Contains(s.FisUid))
            .ToDictionaryAsync(s => s.FisUid, ct);
        foreach (var r in rows)
        {
            if (
                !Guid.TryParse(r["fis_uid"]?.ToString(), out var uid)
                || !states.TryGetValue(uid, out var s)
            )
                continue;
            r["fis_status"] = s.Status;
            r["fis_actual_departure_at"] = s.ActualDepartureAt is { } d ? GenericRows.Iso(d) : null;
            r["fis_actual_return_at"] = s.ActualReturnAt is { } a ? GenericRows.Iso(a) : null;
            r["fis_landing_por_id"] = s.LandingPorId;
            r["fis_pending_reason"] = s.PendingReason;
            r["fis_cancel_reason_code"] = s.CancelReasonCode;
            r["fis_cancel_reason_text"] = s.CancelReasonText;
            if (
                r["fis_planned_fia_id"]?.GetValue<int>() is { } area
                && s.Status is FishingRules.Planned or FishingRules.InProgress
                && r["fis_planned_return_at"] is { } ret
            )
                r["fis_risk_level"] = await eligibility.RiskAsync(
                    area,
                    s.ActualDepartureAt
                        ?? r["fis_planned_departure_at"]!.GetValue<DateTime>().ToUniversalTime(),
                    ret.GetValue<DateTime>().ToUniversalTime(),
                    ct
                );
        }
    }
}
