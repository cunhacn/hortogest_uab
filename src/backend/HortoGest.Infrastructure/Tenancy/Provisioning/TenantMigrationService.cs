/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Ownership;
using HortoGest.Infrastructure.Persistence.Setup;
using HortoGest.Infrastructure.Tenancy.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace HortoGest.Infrastructure.Tenancy.Provisioning;

/// <summary>
/// UC-CAT-07 — migrações de esquema das bases das empresas (cat.TENANT_MIGRATION): db/migrations/*.sql com as instruções
/// separadas por linhas «-- @@». É o único serviço que aplica e regista migrações (ADR-023, ADR-CAT-01).
/// </summary>
[UseCase("UC-CAT-07")]
[Owns(typeof(TenantMigration))]
public sealed class TenantMigrationService(
    IDbContextFactory<CatalogDbContext> catalog,
    TenantConnections connections,
    IConfiguration config
)
{
    private string ScriptsDirectory =>
        SchemaInstaller.ScriptsRoot(config["HortoGest:Tenancy:Scripts"]);

    public static IReadOnlyList<string> Files(string scriptsRoot)
    {
        var dir = Path.Combine(scriptsRoot, "migrations");
        return Directory.Exists(dir)
            ? Directory
                .GetFiles(dir, "*.sql")
                .Select(f => Path.GetFileName(f))
                .OrderBy(f => f, StringComparer.Ordinal)
                .ToList()
            : [];
    }

    /// <summary>Uma base criada com o esquema atual já inclui todas as migrações: ficam registadas como aplicadas.</summary>
    public async Task MarkAllAppliedAsync(
        int tenantId,
        string? scriptsRoot = null,
        CancellationToken ct = default
    )
    {
        await using var db = await catalog.CreateDbContextAsync(ct);
        await MarkAllAppliedAsync(db, tenantId, scriptsRoot ?? ScriptsDirectory, ct);
    }

    /// <summary>Idem, com um contexto do catálogo já aberto (ferramenta de bases e testes).</summary>
    public static async Task MarkAllAppliedAsync(
        CatalogDbContext db,
        int tenantId,
        string scriptsRoot,
        CancellationToken ct = default
    )
    {
        foreach (var m in Files(scriptsRoot))
            if (
                !await db.TenantMigration.AnyAsync(
                    x => x.TmgTntId == tenantId && x.TmgName == m,
                    ct
                )
            )
                db.TenantMigration.Add(new TenantMigration { TmgTntId = tenantId, TmgName = m });
        await db.SaveAsOwnerAsync(typeof(TenantMigrationService), ct);
    }

    /// <summary>Aplica às empresas ativas/suspensas as migrações ainda não aplicadas a cada uma.</summary>
    public async Task<IReadOnlyList<object>> MigrateAllAsync(
        Guid? by,
        CancellationToken ct = default
    )
    {
        await using var db = await catalog.CreateDbContextAsync(ct);
        var tenants = await db
            .Tenant.Where(t =>
                t.StatusView!.Status == TenantStatus.Active
                || t.StatusView!.Status == TenantStatus.Suspended
            )
            .OrderBy(t => t.TntId)
            .ToListAsync(ct);
        var report = new List<object>();
        foreach (var t in tenants)
        {
            var done = (
                await db
                    .TenantMigration.Where(m => m.TmgTntId == t.TntId)
                    .Select(m => m.TmgName)
                    .ToListAsync(ct)
            ).ToHashSet();
            var applied = new List<string>();
            try
            {
                var target = connections.For(t.TntDbName, t.TntConnectionRef, t.TntDbServerVersion);
                foreach (var f in Files(ScriptsDirectory).Where(f => !done.Contains(f)))
                {
                    var text = await File.ReadAllTextAsync(
                        Path.Combine(ScriptsDirectory, "migrations", f),
                        ct
                    );
                    await SchemaInstaller.ExecAsync(target.ConnectionString, Statements(text), ct);
                    db.TenantMigration.Add(new TenantMigration { TmgTntId = t.TntId, TmgName = f });
                    await db.SaveAsOwnerAsync(GetType(), ct);
                    applied.Add(f);
                }
                report.Add(
                    new
                    {
                        tenant = t.TntCode,
                        applied,
                        error = (string?)null,
                    }
                );
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                report.Add(
                    new
                    {
                        tenant = t.TntCode,
                        applied,
                        error = ex.Message,
                    }
                );
            }
            if (applied.Count > 0)
                await TenantEvents.AddAsync(db, t.TntId, by, "MIGRATE", new { applied }, ct);
        }
        return report;
    }

    /// <summary>Instruções de um ficheiro de migração: separadas por linhas «-- @@», sem os comentários iniciais.</summary>
    public static List<string> Statements(string text) =>
        text.Split(
                "\n-- @@",
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
            )
            .Select(s =>
                string.Join(
                        '\n',
                        s.Split('\n')
                            .SkipWhile(l =>
                                l.TrimStart().StartsWith("--", StringComparison.Ordinal)
                                || l.Trim().Length == 0
                            )
                    )
                    .Trim()
            )
            .Where(s => s.Length > 0)
            .ToList();
}
