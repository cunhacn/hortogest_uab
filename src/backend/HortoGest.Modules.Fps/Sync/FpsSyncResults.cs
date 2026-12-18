/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Platform.Data;
using HortoGest.Platform.Sync.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Sync;

/// <summary>Resultados das mutações tratadas pelos comandos do FPS: linha atual (decorada pelo SyncService) ou recusa.</summary>
internal static class FpsSyncResults
{
    public static MutationResult Reject(SyncMutation m, string rule, string message) =>
        new(m.MutationUid, "REJECTED", null, null, [new RuleViolation(rule, message)], []);

    public static async Task<MutationResult> AppliedAsync(
        SyncMutation m,
        GenericRows rows,
        TableCatalog catalog,
        string table,
        string key,
        CancellationToken ct
    )
    {
        var t = catalog.Get(table);
        var row = await rows.GetAsync(t, key, ct);
        return new(
            m.MutationUid,
            "APPLIED",
            row?[$"{t.Prefix.ToLowerInvariant()}_row_version"]?.GetValue<int>(),
            row,
            [],
            []
        );
    }

    public static DateTime? Date(JsonNode? n) =>
        n is null ? null : n.GetValue<DateTime>().ToUniversalTime();

    public static decimal? Dec(JsonNode? n) => n is null ? null : n.GetValue<decimal>();

    public static int? Int(JsonNode? n) => n is null ? null : n.GetValue<int>();

    /// <summary>A pesca pertence à embarcação do tablet (PLTR-003)?</summary>
    public static async Task<Fishing?> OwnFishingAsync(
        HortoGestDbContext db,
        Device device,
        Guid fis,
        CancellationToken ct
    ) =>
        await db.Fishing.FirstOrDefaultAsync(
            f => f.FisUid == fis && f.FisVslId == device.DevAssignedVslId,
            ct
        );
}
