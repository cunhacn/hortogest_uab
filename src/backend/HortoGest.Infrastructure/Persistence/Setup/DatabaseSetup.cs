/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Infrastructure.Tenancy.Catalog;
using HortoGest.Infrastructure.Tenancy.Provisioning;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Infrastructure.Persistence.Setup;

/// <summary>
/// Operações completas de criação de bases MySQL: catálogo (esquema + Identity) e base de uma empresa (esquema + dados de
/// referência + demonstração opcional) e o registo da empresa no catálogo. Usadas pelo aprovisionamento, pelo HortoGest.DbTool e pelos testes de integração.
/// </summary>
public static class DatabaseSetup
{
    public static string Seed(string scriptsRoot, string name) =>
        Path.Combine(scriptsRoot, "seed", name + ".xml");

    /// <summary>Cria a base de catálogo (opcionalmente removendo a anterior).</summary>
    public static async Task CreateCatalogAsync(
        DatabaseTarget catalog,
        bool drop = false,
        string? scriptsRoot = null,
        CancellationToken ct = default
    )
    {
        var root = SchemaInstaller.ScriptsRoot(scriptsRoot);
        var server = DatabaseProviders.Server(catalog.ConnectionString);
        if (drop)
            await SchemaInstaller.DropDatabaseAsync(server, catalog.DatabaseName, ct);
        await SchemaInstaller.CreateDatabaseAsync(server, catalog.DatabaseName, ct);
        await SchemaInstaller.ApplyAsync(catalog, "catalog", root, ct);
        await SchemaInstaller.CreateIdentityTablesAsync(catalog, ct);
        // o esquema atual já inclui as migrações do catálogo: ficam registadas como aplicadas
        await MigrateCatalogAsync(catalog, root, markOnly: true, ct);
    }

    /// <summary>Migrações do catálogo (db/migrations/catalog/*.sql), por ordem do nome.</summary>
    public static IReadOnlyList<string> CatalogMigrationFiles(string scriptsRoot)
    {
        var dir = Path.Combine(scriptsRoot, "migrations", "catalog");
        return Directory.Exists(dir)
            ? Directory
                .GetFiles(dir, "*.sql")
                .Select(f => Path.GetFileName(f))
                .OrderBy(f => f, StringComparer.Ordinal)
                .ToList()
            : [];
    }

    /// <summary>
    /// Aplica ao catálogo as migrações ainda não aplicadas (antes das migrações das empresas, que leem o catálogo). Cada
    /// migração aplicada fica registada como evento global CATALOG_MIGRATE; com <paramref name="markOnly"/> só regista.
    /// </summary>
    public static async Task<IReadOnlyList<string>> MigrateCatalogAsync(
        DatabaseTarget catalog,
        string? scriptsRoot = null,
        bool markOnly = false,
        CancellationToken ct = default
    )
    {
        var root = SchemaInstaller.ScriptsRoot(scriptsRoot);
        await using var db = new CatalogDbContext(
            new DbContextOptionsBuilder<CatalogDbContext>().UseTarget(catalog).Options
        );
        var done = await db
            .TenantEvent.AsNoTracking()
            .Where(e => e.TneTntId == null && e.TneAction == "CATALOG_MIGRATE")
            .Select(e => e.TneDetails)
            .ToListAsync(ct);
        var applied = new List<string>();
        foreach (
            var f in CatalogMigrationFiles(root)
                .Where(f => !done.Any(d => d != null && d.Contains($"\"{f}\"")))
        )
        {
            if (!markOnly)
                await SchemaInstaller.ExecAsync(
                    catalog.ConnectionString,
                    TenantMigrationService.Statements(
                        await File.ReadAllTextAsync(
                            Path.Combine(root, "migrations", "catalog", f),
                            ct
                        )
                    ),
                    ct
                );
            db.TenantEvent.Add(
                new TenantEvent
                {
                    TneAction = "CATALOG_MIGRATE",
                    TneOccurredAt = DateTime.UtcNow,
                    TneDetails = System.Text.Json.JsonSerializer.Serialize(
                        new { file = f, markOnly }
                    ),
                }
            );
            await db.SaveChangesAsync(ct);
            applied.Add(f);
        }
        return applied;
    }

    /// <summary>
    /// O catálogo já existe e está inicializado (a base existe e tem o esquema)? Os scripts criam o catálogo só quando falta
    /// (create-catalog --if-missing); --drop recria-o.
    /// </summary>
    public static async Task<bool> CatalogExistsAsync(
        DatabaseTarget catalog,
        CancellationToken ct = default
    )
    {
        try
        {
            await using var db = new CatalogDbContext(
                new DbContextOptionsBuilder<CatalogDbContext>().UseTarget(catalog).Options
            );
            await db.Tenant.CountAsync(ct);
            return true;
        }
        catch (Exception ex)
            when (ex is System.Data.Common.DbException or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>Cria a base de uma empresa com o esquema e os dados de referência (e a demonstração, se pedida).</summary>
    public static async Task CreateTenantDatabaseAsync(
        DatabaseTarget target,
        bool demo = false,
        bool drop = false,
        string? scriptsRoot = null,
        CancellationToken ct = default
    )
    {
        var root = SchemaInstaller.ScriptsRoot(scriptsRoot);
        var server = DatabaseProviders.Server(target.ConnectionString);
        if (drop)
            await SchemaInstaller.DropDatabaseAsync(server, target.DatabaseName, ct);
        await SchemaInstaller.CreateDatabaseAsync(server, target.DatabaseName, ct);
        await SchemaInstaller.ApplyAsync(target, "schema", root, ct);
        await LoadDataAsync(target, demo, root, ct);
    }

    /// <summary>Dados de referência e, opcionalmente, de demonstração (sem regras de negócio nem auditoria).</summary>
    public static async Task LoadDataAsync(
        DatabaseTarget target,
        bool demo,
        string? scriptsRoot = null,
        CancellationToken ct = default
    )
    {
        var root = SchemaInstaller.ScriptsRoot(scriptsRoot);
        Keys.KeyAllocator.Reset();
        await using (
            var db = new HortoGestDbContext(
                new DbContextOptionsBuilder<HortoGestDbContext>().UseTarget(target).Options
            )
        )
            await DatasetLoader.LoadAsync(db, Seed(root, "reference"), ct: ct);
        if (demo)
            await using (
                var db = new HortoGestDbContext(
                    new DbContextOptionsBuilder<HortoGestDbContext>().UseTarget(target).Options
                )
            )
                await DatasetLoader.LoadAsync(db, Seed(root, "demo"), timeShift: true, ct);
        Keys.KeyAllocator.Reset();
    }

    /// <summary>Regista (ou atualiza) uma empresa ativa no catálogo, a apontar para uma base já criada.</summary>
    public static async Task<int> RegisterTenantAsync(
        DatabaseTarget catalog,
        string code,
        string name,
        DatabaseTarget tenant,
        string? subdomain = null,
        string? nif = null,
        string? scriptsRoot = null,
        CancellationToken ct = default
    )
    {
        await using var db = new CatalogDbContext(
            new DbContextOptionsBuilder<CatalogDbContext>().UseTarget(catalog).Options
        );
        var t = await db.Tenant.FirstOrDefaultAsync(x => x.TntCode == code, ct);
        if (t is null)
            db.Tenant.Add(t = new Tenant { TntCode = code });
        t.TntName = name;
        t.TntDbName = tenant.DatabaseName;
        t.TntDbServerVersion = tenant.ServerVersion;
        t.TntArchivedAt = null;
        t.TntProvisionError = null;
        t.TntSubdomain = string.IsNullOrEmpty(subdomain) ? null : subdomain;
        t.TntNif = string.IsNullOrEmpty(nif) ? t.TntNif : nif;
        t.TntProvisionedAt ??= DateTime.UtcNow;
        await db.SaveAsOwnerAsync(typeof(TenantProvisioner), ct);
        // as migrações existentes já estão incluídas no esquema com que a base foi criada
        await TenantMigrationService.MarkAllAppliedAsync(
            db,
            t.TntId,
            SchemaInstaller.ScriptsRoot(scriptsRoot),
            ct
        );
        return t.TntId;
    }
}
