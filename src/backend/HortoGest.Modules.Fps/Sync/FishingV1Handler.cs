/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;
using HortoGest.Domain.Fps;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Modules.Fps.Services;
using HortoGest.Platform.Data;
using HortoGest.Platform.Sync;
using HortoGest.Platform.Sync.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Sync;

/// <summary>
/// Protocolo v1 (ADR-054, temporário): o tablet antigo altera fis_status na própria pesca. A passagem a IN_PROGRESS é
/// convertida na partida (presenças recolhidas das alterações v1 à escala já recebidas deste dispositivo) e a passagem a
/// COMPLETED no fim da pesca (gasóleo da última leitura de chegada). Qualquer outra alteração a bordo é recusada.
/// </summary>
public sealed class FishingV1Handler(
    HortoGestDbContext db,
    DepartureService departures,
    CompletionService completions,
    GenericRows rows,
    TableCatalog catalog
) : ISyncCommandHandler
{
    public string DeviceType => "TABLET";
    public string Table => "FISHING";

    public async Task<MutationResult> HandleAsync(
        Device device,
        SyncMutation m,
        CancellationToken ct
    )
    {
        if (m.Op != 'U' || !Guid.TryParse(m.Key, out var fis))
            return FpsSyncResults.Reject(
                m,
                "PLT-RF-007",
                "A bordo só se pode iniciar ou finalizar a pesca."
            );
        if (await FpsSyncResults.OwnFishingAsync(db, device, fis, ct) is not { } f)
            return FpsSyncResults.Reject(
                m,
                "PLTR-003",
                "O registo não pertence à embarcação deste dispositivo."
            );
        var to = m.Changed["fis_status"]?.ToString();
        var state = await FishingFacts.OfAsync(db, fis, ct);
        if (to == FishingRules.InProgress && state.Departure is null)
        {
            var at = FpsSyncResults.Date(m.Changed["fis_actual_departure_at"])
                ?? m.ClientAt.ToUniversalTime();
            var remarks = m.Changed["fis_remarks"]?.ToString();
            await departures.StartAsync(
                fis,
                at,
                null,
                null,
                await V1PresencesAsync(device, fis, ct),
                remarks,
                null,
                ct
            );
        }
        else if (to == FishingRules.Completed && state.Completion is null)
        {
            var at = FpsSyncResults.Date(m.Changed["fis_actual_return_at"])
                ?? m.ClientAt.ToUniversalTime();
            var port = FpsSyncResults.Int(m.Changed["fis_landing_por_id"]) ?? f.FisDeparturePorId;
            var fuel = await db
                .FishingDetails.AsNoTracking()
                .Where(d =>
                    d.FsdFisUid == fis
                    && !d.FsdIsDeleted
                    && (d.FsdPhase == "ARRIVAL" || d.FsdPhase == "LANDING")
                )
                .OrderByDescending(d => d.FsdRecordedAt)
                .Select(d => d.FsdFuelLevelL)
                .FirstOrDefaultAsync(ct);
            await completions.RecordAsync(f, at, port, fuel, null, null, null, null, ct);
        }
        else if (to is not (FishingRules.InProgress or FishingRules.Completed))
            return FpsSyncResults.Reject(
                m,
                "PLT-RF-007",
                "A bordo só se pode iniciar ou finalizar a pesca."
            );
        return await FpsSyncResults.AppliedAsync(m, rows, catalog, Table, m.Key, ct);
    }

    /// <summary>Presenças enviadas antes pelo tablet v1 (alterações e inserções de FISHING_CREW guardadas na caixa de entrada).</summary>
    private async Task<IReadOnlyList<DepartureService.Presence>> V1PresencesAsync(
        Device device,
        Guid fis,
        CancellationToken ct
    )
    {
        var crew = await db
            .FishingCrew.AsNoTracking()
            .Where(c => c.FscFisUid == fis)
            .ToDictionaryAsync(c => c.FscUid.ToString(), ct);
        var inbox = await db
            .SyncInbox.AsNoTracking()
            .Where(i =>
                i.SyiDevId == device.DevId
                && i.SyiTableName == "FISHING_CREW"
                && i.SyiStatus == "APPLIED"
            )
            .OrderBy(i => i.SyiReceivedAt)
            .ThenBy(i => i.SyiClientCreatedAt)
            .Select(i => new
            {
                i.SyiRowKey,
                i.SyiOperation,
                i.SyiPayload,
            })
            .ToListAsync(ct);
        var byEmployee = new Dictionary<int, DepartureService.Presence>();
        foreach (var i in inbox)
        {
            if (JsonNode.Parse(i.SyiPayload) is not JsonObject p)
                continue;
            int emp;
            int? cat;
            bool lastMinute;
            if (crew.TryGetValue(i.SyiRowKey, out var c))
            {
                emp = c.FscEmpId;
                cat = c.FscEjcId;
                lastMinute = false;
            }
            else if (
                i.SyiOperation == 'I'
                && p["fsc_fis_uid"]?.ToString() == fis.ToString()
                && FpsSyncResults.Int(p["fsc_emp_id"]) is { } e
            )
            {
                emp = e;
                cat = FpsSyncResults.Int(p["fsc_ejc_id"]);
                lastMinute = true;
            }
            else
                continue;
            if (p["fsc_is_deleted"]?.GetValue<bool>() == true)
            {
                byEmployee.Remove(emp);
                continue;
            }
            if (
                p["fsc_present"] is { } present
                && present.GetValueKind() != System.Text.Json.JsonValueKind.Null
            )
                byEmployee[emp] = new(
                    emp,
                    cat,
                    present.GetValue<bool>(),
                    p["fsc_absence_reason"]?.ToString(),
                    lastMinute
                );
            else if (lastMinute)
                byEmployee[emp] = new(emp, cat, true, null, true);
        }
        return byEmployee.Values.ToList();
    }
}
