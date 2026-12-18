/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json;
using System.Text.Json.Nodes;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Platform.Data;
using HortoGest.Platform.Rules;
using HortoGest.Platform.Sync.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Platform.Sync;

/// <summary>
/// Protocolo de sincronização offline-first (ADR-006, PLTR-005):
/// push idempotente por mutação (registo em plt.SYNC_INBOX), merge a três vias por campo
/// (o servidor ganha quando ambos alteraram o mesmo campo), regras revalidadas pelos triggers e validadores;
/// pull incremental a partir de plt.CHANGE_LOG filtrado pelo âmbito do dispositivo.
/// </summary>
[UseCase("UC-PLT-07")]
[Owns(typeof(SyncInbox))]
[Owns(typeof(SyncCheckpoint))]
public sealed class SyncService(
    HortoGestDbContext db,
    TableCatalog catalog,
    GenericRows rows,
    SyncRegistry registry,
    IEnumerable<ISyncMutationValidator> validators,
    IEnumerable<ISyncCommandHandler> commands,
    IEnumerable<ISyncRowDecorator> decorators,
    OwnershipRegistry ownership,
    TimeProvider time
) : OwnerService(db)
{
    /// <summary>Regista o contacto do dispositivo: versão da app e data da última sincronização (ADR-PLT-04).</summary>
    public async Task TouchAsync(Guid deviceId, string? appVersion, CancellationToken ct = default)
    {
        var cp = await Db.SyncCheckpoint.FirstOrDefaultAsync(
            s => s.SycDevId == deviceId && s.SycScope == ContactScope,
            ct
        );
        if (cp is null)
            Db.SyncCheckpoint.Add(
                cp = new SyncCheckpoint
                {
                    SycDevId = deviceId,
                    SycScope = ContactScope,
                    SycLastPulledChgId = 0,
                }
            );
        cp.SycLastSyncAt = time.GetUtcNow().UtcDateTime;
        if (!string.IsNullOrWhiteSpace(appVersion))
            cp.SycAppVersion = appVersion;
        await SaveAsync(ct);
    }

    /// <summary>Âmbito do ponto de sincronização que guarda o último contacto do dispositivo.</summary>
    public const string ContactScope = "DEVICE";

    public const int MaxBatch = 50;
    public const int FishingWindowDays = 30;

    public async Task<IReadOnlyList<MutationResult>> PushAsync(
        Device device,
        PushRequest req,
        CancellationToken ct
    )
    {
        var results = new List<MutationResult>();
        // as alterações da sincronização ficam com a origem SYNC nos históricos (ex.: estados da pesca)
        Db.Changes.Source = "SYNC";
        Db.Changes.LegacyV1 = req.ProtocolVersion < 2;
        foreach (var m in req.Mutations.Take(MaxBatch))
        {
            var existing = await Db
                .SyncInbox.AsNoTracking()
                .FirstOrDefaultAsync(i => i.SyiMutationUid == m.MutationUid, ct);
            if (existing?.SyiResult is { } stored)
            {
                results.Add(JsonSerializer.Deserialize<MutationResult>(stored, Http.Json.Web)!);
                continue;
            }
            // cada mutação é atómica com o seu registo na caixa de entrada (idempotência): uma transação por mutação
            MutationResult r;
            var committed = false;
            var failed = false;
            await using (var tx = await Db.Database.BeginTransactionAsync(ct))
            {
                try
                {
                    r = await ApplyAsync(device, m, ct);
                    if (r.Status != "REJECTED")
                    {
                        await InboxAsync(device, m, r, ct);
                        await tx.CommitAsync(ct);
                        committed = true;
                    }
                }
                catch (DomainException de)
                {
                    Db.ChangeTracker.Clear();
                    r = new MutationResult(
                        m.MutationUid,
                        "REJECTED",
                        null,
                        null,
                        de.Violations,
                        []
                    );
                    failed = true;
                }
                catch (Exception ex) when (DbErrors.ToViolations(ex) is { } v)
                {
                    Db.ChangeTracker.Clear();
                    r = new MutationResult(m.MutationUid, "REJECTED", null, null, v, []);
                    failed = true;
                }
                if (!committed)
                    await tx.RollbackAsync(ct);
            }
            if (!committed)
            {
                Db.ChangeTracker.Clear();
                if (failed)
                    r = r with { Row = await CurrentRowAsync(m, ct) };
                await InboxAsync(device, m, r, ct);
            }
            results.Add(r);
        }
        await TouchAsync(device.DevId, req.AppVersion, ct);
        Db.Changes.Source = "USER";
        return results;
    }

    private async Task InboxAsync(
        Device device,
        SyncMutation m,
        MutationResult r,
        CancellationToken ct
    )
    {
        Db.SyncInbox.Add(
            new SyncInbox
            {
                SyiMutationUid = m.MutationUid,
                SyiDevId = device.DevId,
                SyiTableName = m.Table.ToUpperInvariant(),
                SyiRowKey = m.Key,
                SyiOperation = m.Op,
                SyiBaseRowVersion = m.BaseVersion,
                SyiPayload = m.Changed.ToJsonString(),
                SyiClientCreatedAt = m.ClientAt.ToUniversalTime(),
                SyiStatus = r.Status,
                SyiResult = JsonSerializer.Serialize(r, Http.Json.Web),
            }
        );
        Db.ChangeTracker.DetectChanges();
        if (r.Status == "CONFLICT")
            await Notifications.NotifyRolesAsync(
                Db,
                [Security.Roles.FleetManager],
                "SYNC_CONFLICT",
                "WARNING",
                "Conflito de sincronização",
                $"{device.DevName}: alteração a {m.Table} ({string.Join(", ", r.Conflicts)}) não aplicada — prevaleceu o valor do servidor.",
                m.Table,
                m.Key,
                device.DevAssignedVslId,
                ct
            );
        await SaveAsync(ct);
    }

    private async Task<JsonObject?> CurrentRowAsync(SyncMutation m, CancellationToken ct) =>
        catalog.Find(m.Table) is { } t ? await rows.GetAsync(t, m.Key, ct) : null;

    private async Task<MutationResult> ApplyAsync(
        Device device,
        SyncMutation m,
        CancellationToken ct
    )
    {
        MutationResult Reject(string rule, string msg) =>
            new(m.MutationUid, "REJECTED", null, null, [new RuleViolation(rule, msg)], []);
        // ADR-PLT-05: alterações com tratamento próprio são entregues ao serviço dono da classe
        if (
            commands.FirstOrDefault(c =>
                c.DeviceType == device.DevDeviceType
                && c.Table.Equals(m.Table, StringComparison.OrdinalIgnoreCase)
            ) is
            { } handler
        )
            return await DecorateAsync(m.Table, await handler.HandleAsync(device, m, ct), ct);
        var policy = registry.Find(device.DevDeviceType, m.Table);
        if (policy is null || !policy.Ops.Contains(m.Op))
            return Reject(
                "PLT-RF-007",
                $"Operação {m.Op} em {m.Table} não permitida a este dispositivo."
            );
        var t = catalog.Get(policy.Table);
        var changed = new JsonObject();
        foreach (var (k, v) in m.Changed)
        {
            var col = t.Col(k);
            if (col is null || t.IsAuditColumn(col.Name) || col.Pk)
                continue;
            if (
                policy.WritableColumns is not null
                && !policy.WritableColumns.Contains(col.Name.ToLowerInvariant())
            )
                return Reject("PLT-RF-007", $"Campo {k} não editável no dispositivo.");
            changed[col.Name.ToLowerInvariant()] = v?.DeepClone();
        }

        // tabelas só-de-acréscimo com chave numérica gerada no servidor (ex.: VESSEL_POSITION): a chave do dispositivo é apenas local
        var serverKey =
            m.Op == 'I'
            && t.Col(t.PkColumn) is { } pkc
            && (
                pkc.Type.StartsWith("BIGINT", StringComparison.OrdinalIgnoreCase)
                || pkc.Type.StartsWith("INT", StringComparison.OrdinalIgnoreCase)
            );
        var current = serverKey ? null : await rows.GetAsync(t, m.Key, ct);
        var op = m.Op == 'I' && current is not null ? 'U' : m.Op; // reenvio de uma inserção já aplicada
        if (op is 'U' or 'D' && current is null)
            return Reject("PLT-RF-007", "Registo inexistente no servidor.");

        // âmbito: o registo tem de pertencer à embarcação do dispositivo
        var after = (current?.DeepClone().AsObject()) ?? new JsonObject();
        foreach (var (k, v) in changed)
            after[k] = v?.DeepClone();
        if (!serverKey)
            after[t.PkColumn] = m.Key;
        if (!await InScopeAsync(device, policy, after, ct))
            return Reject("PLTR-003", "O registo não pertence à embarcação deste dispositivo.");

        var conflicts = new List<string>();
        if (op == 'U')
        {
            var rv = $"{t.Prefix.ToLowerInvariant()}_row_version";
            var serverVersion = current![rv]?.GetValue<int>();
            if (m.BaseVersion is not null && serverVersion != m.BaseVersion)
            {
                // merge a três vias: aplica apenas campos que o servidor não alterou desde a versão do dispositivo
                foreach (var k in changed.Select(kv => kv.Key).ToList())
                {
                    var baseVal = m.Base?[k];
                    if (m.Base is null || !JsonRowExtensions.JsonEquals(baseVal, current[k]))
                    {
                        if (!JsonRowExtensions.JsonEquals(changed[k], current[k]))
                            conflicts.Add(k);
                        changed.Remove(k);
                    }
                }
                if (conflicts.Count > 0 && policy.ServerAuthoritative)
                    return new MutationResult(
                        m.MutationUid,
                        "REJECTED",
                        serverVersion,
                        current,
                        [new RuleViolation("PLTR-005", "Dados autoritativos no servidor.")],
                        conflicts
                    );
                after = current.DeepClone().AsObject();
                foreach (var (k, v) in changed)
                    after[k] = v?.DeepClone();
            }
        }
        if (op == 'D')
        {
            var del = $"{t.Prefix.ToLowerInvariant()}_is_deleted";
            if (!t.HasColumn(del))
                return Reject("PLT-RF-007", "Eliminação não suportada nesta tabela.");
            changed = new JsonObject { [del] = true };
            after[del] = true;
        }

        var ctxV = new SyncValidationContext(Db, device, t.Name, op, current, after);
        foreach (var v in validators)
        {
            var violations = await v.ValidateAsync(ctxV, ct);
            if (violations.Count > 0)
                return new MutationResult(
                    m.MutationUid,
                    "REJECTED",
                    null,
                    current,
                    violations,
                    conflicts
                );
        }

        // escrita genérica (tabelas do diário de bordo e outras sem tratamento próprio) em nome do serviço dono da tabela (ADR-PLT-05)
        using var owner = OwnerOf(t.Name) is { } svc ? OwnerScope.Enter(svc) : null;
        JsonObject? row;
        if (op == 'I')
        {
            var insert = new JsonObject();
            foreach (var (k, v) in after)
                if (v is not null && t.HasColumn(k))
                    insert[k] = v.DeepClone();
            var origin = $"{t.Prefix.ToLowerInvariant()}_origin_dev_id";
            if (t.HasColumn(origin))
                insert[origin] = device.DevId.ToString();
            row = await rows.InsertAsync(t, insert, ct);
        }
        else
        {
            var diff = new JsonObject();
            foreach (var (k, v) in after)
                if (
                    k != t.PkColumn
                    && t.Col(k) is { } c
                    && !t.IsAuditColumn(c.Name)
                    && !JsonRowExtensions.JsonEquals(v, current![k])
                )
                    diff[k] = v?.DeepClone();
            row = diff.Count == 0 ? current : await rows.UpdateAsync(t, m.Key, diff, null, ct);
        }
        foreach (var v in validators)
            await v.AfterApplyAsync(ctxV, row!, ct);
        var version = row?[$"{t.Prefix.ToLowerInvariant()}_row_version"]?.GetValue<int>();
        return await DecorateAsync(
            t.Name,
            new MutationResult(
                m.MutationUid,
                conflicts.Count > 0 ? "CONFLICT" : "APPLIED",
                version,
                row,
                [],
                conflicts
            ),
            ct
        );
    }

    /// <summary>Serviço dono da tabela (mapa CRUD/AD), ou nulo para as tabelas técnicas.</summary>
    private Type? OwnerOf(string table)
    {
        if (EntityTypes.Of(table) is not { } type)
            return null;
        if (ownership.Parts.TryGetValue(type, out var whole))
            type = whole;
        return ownership.OwnersOf(type).TryGetValue("*", out var s) ? s : null;
    }

    private async Task<MutationResult> DecorateAsync(
        string table,
        MutationResult r,
        CancellationToken ct
    )
    {
        if (r.Row is { } row)
            await DecorateRowsAsync(table, [row], ct);
        return r;
    }

    private async Task DecorateRowsAsync(
        string table,
        IReadOnlyList<JsonObject> list,
        CancellationToken ct
    )
    {
        foreach (
            var d in decorators.Where(d =>
                d.Table.Equals(table, StringComparison.OrdinalIgnoreCase)
            )
        )
            await d.DecorateAsync(Db, list, ct);
    }

    private async Task<bool> InScopeAsync(
        Device device,
        SyncTablePolicy policy,
        JsonObject row,
        CancellationToken ct
    )
    {
        if (policy.Global)
            return true;
        if (policy.DeviceColumn is { } dc)
            return Guid.TryParse(row[dc]?.ToString(), out var d) && d == device.DevId;
        if (policy.ParentDevice is { } pd)
        {
            if (row[pd.Column]?.ToString() is not { Length: > 0 } parentKey)
                return false;
            var parent = await rows.GetAsync(catalog.Get(pd.ParentTable), parentKey, ct);
            return Guid.TryParse(parent?[pd.ParentDeviceColumn]?.ToString(), out var pdv)
                && pdv == device.DevId;
        }
        if (device.DevAssignedVslId is not { } vessel)
            return false;
        if (policy.VesselColumn is { } vc)
            return row[vc]?.GetValue<int>() == vessel;
        if (
            policy.ParentFishingColumn is { } pc
            && Guid.TryParse(row[pc]?.GetValue<string>(), out var fis)
        )
            return await Db.Fishing.AnyAsync(f => f.FisUid == fis && f.FisVslId == vessel, ct);
        return false;
    }

    public async Task<PullResponse> PullAsync(
        Device device,
        long since,
        int limit,
        CancellationToken ct
    )
    {
        limit = Math.Clamp(limit, 1, 1000);
        var policies = registry
            .For(device.DevDeviceType)
            .ToDictionary(p => p.Table.ToUpperInvariant());
        if (policies.Count == 0)
            return new PullResponse([], since, false);
        var vessel = device.DevAssignedVslId ?? 0;
        var tables = policies.Keys.ToArray();
        var log = await Db
            .ChangeLog.AsNoTracking()
            .Where(c => c.ChgId > since && tables.Contains(c.ChgTableName))
            .OrderBy(c => c.ChgId)
            .Take(limit + 1)
            .ToListAsync(ct);
        var hasMore = log.Count > limit;
        if (hasMore)
            log.RemoveAt(log.Count - 1);
        var latest = log.GroupBy(c => (c.ChgTableName, c.ChgRowKey))
            .Select(g => g.Last())
            .OrderBy(c => c.ChgId)
            .ToList();

        var windowStart = time.GetUtcNow().UtcDateTime.AddDays(-FishingWindowDays);
        var fishings = (
            await Db
                .Fishing.AsNoTracking()
                .Where(f =>
                    f.FisVslId == vessel
                    && (
                        f.FisPlannedDepartureAt >= windowStart
                        || f.StatusView!.Status == "IN_PROGRESS"
                    )
                )
                .Select(f => f.FisUid)
                .ToListAsync(ct)
        )
            .Select(g => g.ToString())
            .ToHashSet();

        var changes = new List<PullChange>();
        foreach (var grp in latest.GroupBy(c => c.ChgTableName))
        {
            var p = policies[grp.Key];
            var t = catalog.Get(p.Table);
            var fetched = (
                await rows.GetManyAsync(t, grp.Select(c => c.ChgRowKey).ToList(), ct)
            ).ToDictionary(r => r[t.PkColumn]!.ToString());
            var parentOwned = new HashSet<string>();
            if (p.ParentDevice is { } pd)
            {
                var pt = catalog.Get(pd.ParentTable);
                var keys = fetched
                    .Values.Select(r => r[pd.Column]?.ToString())
                    .OfType<string>()
                    .Distinct()
                    .ToList();
                foreach (var pr in await rows.GetManyAsync(pt, keys, ct))
                    if (
                        Guid.TryParse(pr[pd.ParentDeviceColumn]?.ToString(), out var pdv)
                        && pdv == device.DevId
                    )
                        parentOwned.Add(pr[pt.PkColumn]!.ToString());
            }
            foreach (var c in grp)
            {
                if (!fetched.TryGetValue(c.ChgRowKey, out var row))
                    continue;
                var keep =
                    p.Global ? true
                    : p.DeviceColumn is { } dc
                        ? Guid.TryParse(row[dc]?.ToString(), out var dv) && dv == device.DevId
                    : p.ParentDevice is { } ppd
                        ? parentOwned.Contains(row[ppd.Column]?.ToString() ?? "")
                    : p.Table.Equals("FISHING", StringComparison.OrdinalIgnoreCase)
                        ? fishings.Contains(c.ChgRowKey)
                    : p.ParentFishingColumn is { } pc ? fishings.Contains(row[pc]?.ToString() ?? "")
                    : p.VesselColumn is { } vc && row[vc]?.GetValue<int>() == vessel;
                if (keep)
                    changes.Add(new PullChange(c.ChgId, p.Table, c.ChgOperation, row));
            }
            await DecorateRowsAsync(
                p.Table,
                changes.Where(c => c.Table == p.Table).Select(c => c.Row).ToList(),
                ct
            );
        }
        changes.Sort((a, b) => a.ChgId.CompareTo(b.ChgId));
        var next = log.Count > 0 ? log[^1].ChgId : since;
        var scope = device.DevAssignedVslId is null
            ? device.DevDeviceType
            : $"{device.DevDeviceType}_VESSEL_{vessel}";
        var cp = await Db.SyncCheckpoint.FirstOrDefaultAsync(
            s => s.SycDevId == device.DevId && s.SycScope == scope,
            ct
        );
        if (cp is null)
            Db.SyncCheckpoint.Add(
                new SyncCheckpoint
                {
                    SycDevId = device.DevId,
                    SycScope = scope,
                    SycLastPulledChgId = next,
                }
            );
        else
            cp.SycLastPulledChgId = next;
        (
            cp
            ?? Db.SyncCheckpoint.Local.First(s => s.SycDevId == device.DevId && s.SycScope == scope)
        ).SycLastSyncAt = time.GetUtcNow().UtcDateTime;
        await SaveAsync(ct);
        return new PullResponse(changes, next, hasMore);
    }
}
