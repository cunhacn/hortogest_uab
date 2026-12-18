/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Modules.Fps.Services;
using HortoGest.Platform.Data;
using HortoGest.Platform.Sync;
using HortoGest.Platform.Sync.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Sync;

/// <summary>
/// v2 (ADR-054, ADR-PLT-05): fim da pesca registado a bordo — inserção em FISHING_COMPLETION (os porões e as alocações
/// chegam antes, pela sincronização genérica em nome do mesmo serviço); entregue ao <see cref="CompletionService"/>.
/// </summary>
public sealed class CompletionSyncHandler(
    HortoGestDbContext db,
    CompletionService completions,
    GenericRows rows,
    TableCatalog catalog
) : ISyncCommandHandler
{
    public string DeviceType => "TABLET";
    public string Table => "FISHING_COMPLETION";

    public async Task<MutationResult> HandleAsync(
        Device device,
        SyncMutation m,
        CancellationToken ct
    )
    {
        if (m.Op != 'I')
            return FpsSyncResults.Reject(
                m,
                "PLT-RF-007",
                "O fim da pesca só é registado (inserção)."
            );
        var key = Guid.Parse(m.Key);
        if (await db.FishingCompletion.AnyAsync(d => d.FcmUid == key, ct))
            return await FpsSyncResults.AppliedAsync(m, rows, catalog, Table, m.Key, ct);
        var c = m.Changed;
        if (
            !Guid.TryParse(c["fcm_fis_uid"]?.ToString(), out var fis)
            || await FpsSyncResults.OwnFishingAsync(db, device, fis, ct) is not { } f
        )
            return FpsSyncResults.Reject(
                m,
                "PLTR-003",
                "A pesca não pertence à embarcação deste dispositivo."
            );
        await completions.RecordAsync(
            f,
            FpsSyncResults.Date(c["fcm_actual_return_at"]) ?? m.ClientAt.ToUniversalTime(),
            c["fcm_landing_por_id"]!.GetValue<int>(),
            FpsSyncResults.Dec(c["fcm_fuel_left_l"]),
            FpsSyncResults.Dec(c["fcm_engine_hours"]),
            FpsSyncResults.Dec(c["fcm_miles_nm"]),
            c["fcm_remarks"]?.ToString(),
            key,
            ct
        );
        return await FpsSyncResults.AppliedAsync(m, rows, catalog, Table, m.Key, ct);
    }
}
