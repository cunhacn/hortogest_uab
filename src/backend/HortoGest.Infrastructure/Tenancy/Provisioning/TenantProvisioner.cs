/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.RegularExpressions;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Infrastructure.Persistence.Setup;
using HortoGest.Infrastructure.Tenancy.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace HortoGest.Infrastructure.Tenancy.Provisioning;

/// <summary>
/// UC-CAT-02 — criação e dados da empresa (cat.TENANT, ADR-021): cria a base MySQL, aplica o esquema e os dados de
/// referência e regista o resultado do aprovisionamento. A imagem (UC-CAT-04), a suspensão (UC-CAT-05), os utilizadores
/// (UC-CAT-06) e as migrações (UC-CAT-07) são de outros serviços, que este chama (ADR-CAT-01).
/// </summary>
[UseCase("UC-CAT-02")]
[Owns(typeof(Tenant))]
public sealed partial class TenantProvisioner(
    IDbContextFactory<CatalogDbContext> catalog,
    TenantConnections connections,
    TenantStore store,
    TenantBrandingService branding,
    TenantMigrationService migrations,
    MembershipService members,
    IConfiguration config,
    ILogger<TenantProvisioner> log
)
{
    public const int MaxLogoBytes = TenantBrandingService.MaxLogoBytes;

    [GeneratedRegex("^[a-z][a-z0-9-]{1,29}$")]
    private static partial Regex CodeRx();

    [GeneratedRegex("^[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?$")]
    internal static partial Regex SubRx();

    /// <summary>Diretório db/ com out/mysql/, seed/ e migrations/.</summary>
    public string ScriptsDirectory =>
        SchemaInstaller.ScriptsRoot(config["HortoGest:Tenancy:Scripts"]);

    public static string DefaultDbName(string code) => "hortogest_t_" + code.Replace('-', '_');

    /// <summary>Migrações de esquema das empresas (db/migrations/*.sql) — ver <see cref="TenantMigrationService"/>.</summary>
    public static IReadOnlyList<string> MigrationFiles(string scriptsRoot) =>
        TenantMigrationService.Files(scriptsRoot);

    public async Task<TenantInfo> CreateAsync(
        NewTenant req,
        Guid? by,
        CancellationToken ct = default
    )
    {
        var code = req.Code.Trim().ToLowerInvariant();
        var sub = string.IsNullOrWhiteSpace(req.Subdomain)
            ? null
            : req.Subdomain.Trim().ToLowerInvariant();
        var dbName = (req.DbName ?? DefaultDbName(code)).ToLowerInvariant();
        if (!CodeRx().IsMatch(code))
            throw new ProvisioningException(
                "CATR-001",
                "Código inválido: 2 a 30 caracteres, minúsculas, algarismos e hífen, a começar por letra."
            );
        if (sub is not null && !SubRx().IsMatch(sub))
            throw new ProvisioningException("CATR-001", "Subdomínio inválido (RFC 1035).");
        TenantBrandingService.CheckColor(req.PrimaryColor);
        if (string.IsNullOrWhiteSpace(req.Name))
            throw new ProvisioningException("CATR-001", "Indique o nome da empresa.");

        await using var db = await catalog.CreateDbContextAsync(ct);
        if (
            await db.Tenant.AnyAsync(
                t =>
                    t.TntCode == code
                    || t.TntDbName == dbName
                    || (sub != null && t.TntSubdomain == sub)
                    || (req.Nif != null && t.TntNif == req.Nif),
                ct
            )
        )
            throw new ProvisioningException(
                "CATR-001",
                "Já existe uma empresa com esse código, subdomínio, NIF ou base de dados."
            );
        var t = new Tenant
        {
            TntCode = code,
            TntName = req.Name.Trim(),
            TntLegalName = req.LegalName,
            TntNif = string.IsNullOrWhiteSpace(req.Nif) ? null : req.Nif.Trim(),
            TntSubdomain = sub,
            TntDbName = dbName,
            TntConnectionRef = req.ConnectionRef,
            TntCreatedBy = by,
            TntDbServerVersion = string.IsNullOrWhiteSpace(req.ServerVersion)
                ? null
                : req.ServerVersion.Trim(),
        };
        db.Tenant.Add(t);
        await db.SaveAsOwnerAsync(GetType(), ct);
        await TenantEvents.AddAsync(
            db,
            t.TntId,
            by,
            "CREATE",
            new
            {
                code,
                dbName,
                sub,
            },
            ct
        );
        try
        {
            var target = connections.For(dbName, t.TntConnectionRef, t.TntDbServerVersion);
            await SchemaInstaller.CreateDatabaseAsync(
                connections.Server(t.TntConnectionRef),
                dbName,
                ct
            );
            await SchemaInstaller.ApplyAsync(target, "schema", ScriptsDirectory, ct);
            await DatabaseSetup.LoadDataAsync(target, demo: false, ScriptsDirectory, ct);
            await migrations.MarkAllAppliedAsync(t.TntId, ScriptsDirectory, ct);
            t.TntProvisionedAt = DateTime.UtcNow;
            t.TntProvisionError = null;
            await db.SaveAsOwnerAsync(GetType(), ct);
            if (!string.IsNullOrWhiteSpace(req.PrimaryColor))
                await branding.SetColorAsync(t.TntId, req.PrimaryColor, by, ct);
            store.Invalidate();
            var info = await store.FindAsync(code, ct)
                ?? throw new ProvisioningException("CATR-005", "Empresa inexistente.");
            if (req.Admin is { } admin)
                await members.AddUserAsync(
                    info,
                    admin with
                    {
                        Roles = admin.Roles is { Count: > 0 } r ? r : ["ADMIN"],
                    },
                    tenantAdmin: true,
                    by,
                    ct
                );
            await TenantEvents.AddAsync(db, t.TntId, by, "PROVISIONED", new { dbName }, ct);
            log.LogInformation("Empresa {Code} aprovisionada na base {Db}", code, dbName);
            return info;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            t.TntProvisionError = ex.Message.Length > 500 ? ex.Message[..500] : ex.Message;
            t.TntProvisionedAt = null;
            await db.SaveAsOwnerAsync(GetType(), CancellationToken.None);
            await TenantEvents.AddAsync(
                db,
                t.TntId,
                by,
                "FAILED",
                new { error = t.TntProvisionError },
                CancellationToken.None
            );
            store.Invalidate();
            log.LogError(ex, "Falhou o aprovisionamento da empresa {Code}", code);
            throw;
        }
    }

    /// <summary>Nome, designação legal, NIF e subdomínio (a cor é da imagem da empresa, UC-CAT-04).</summary>
    public async Task UpdateAsync(
        int tenantId,
        string name,
        string? legalName,
        string? nif,
        string? subdomain,
        Guid? by,
        CancellationToken ct = default
    )
    {
        var sub = string.IsNullOrWhiteSpace(subdomain) ? null : subdomain.Trim().ToLowerInvariant();
        if (sub is not null && !SubRx().IsMatch(sub))
            throw new ProvisioningException("CATR-001", "Subdomínio inválido (RFC 1035).");
        await using var db = await catalog.CreateDbContextAsync(ct);
        var t = await db.Tenant.FirstOrDefaultAsync(x => x.TntId == tenantId, ct)
            ?? throw new ProvisioningException("CATR-005", "Empresa inexistente.");
        if (
            sub is not null
            && await db.Tenant.AnyAsync(x => x.TntId != tenantId && x.TntSubdomain == sub, ct)
        )
            throw new ProvisioningException("CATR-001", "Subdomínio já usado por outra empresa.");
        t.TntName = name.Trim();
        t.TntLegalName = legalName;
        t.TntNif = string.IsNullOrWhiteSpace(nif) ? null : nif.Trim();
        t.TntSubdomain = sub;
        t.TntUpdatedBy = by;
        await db.SaveAsOwnerAsync(GetType(), ct);
        await TenantEvents.AddAsync(db, t.TntId, by, "UPDATE", new { name, sub }, ct);
        store.Invalidate();
    }

    /// <summary>Arquiva a empresa (deixa de estar disponível; os dados mantêm-se).</summary>
    public async Task ArchiveAsync(int tenantId, Guid? by, CancellationToken ct = default)
    {
        await using var db = await catalog.CreateDbContextAsync(ct);
        var t = await db.Tenant.FirstOrDefaultAsync(x => x.TntId == tenantId, ct)
            ?? throw new ProvisioningException("CATR-005", "Empresa inexistente.");
        t.TntArchivedAt = DateTime.UtcNow;
        t.TntUpdatedBy = by;
        await db.SaveAsOwnerAsync(GetType(), ct);
        await TenantEvents.AddAsync(db, t.TntId, by, "ARCHIVE", new { }, ct);
        store.Invalidate();
    }
}
