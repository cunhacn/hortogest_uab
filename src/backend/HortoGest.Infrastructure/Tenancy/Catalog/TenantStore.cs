/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace HortoGest.Infrastructure.Tenancy.Catalog;

/// <summary>
/// Leitura das empresas e associações do catálogo com cache curta (30 s) — o catálogo é consultado em cada pedido,
/// mas raramente muda. <see cref="Invalidate"/> é chamado pela Gestão de Empresas no mesmo processo; noutros processos
/// as alterações (ex.: suspensão) ficam visíveis em, no máximo, 30 s.
/// </summary>
public sealed class TenantStore(
    IDbContextFactory<CatalogDbContext> catalog,
    IConfiguration config,
    TimeProvider time
)
{
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(30);
    private readonly ConcurrentDictionary<string, (TenantInfo? Value, DateTimeOffset At)> _byCode =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, (TenantInfo? Value, DateTimeOffset At)> _bySub =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<
        (int, Guid),
        (string? Value, DateTimeOffset At)
    > _members = new();

    public string? DefaultTenantCode => config["HortoGest:Tenancy:DefaultTenant"];
    public string? BaseDomain => config["HortoGest:Tenancy:BaseDomain"];
    public bool PublicDirectory => config.GetValue("HortoGest:Tenancy:PublicDirectory", false);

    private bool Fresh(DateTimeOffset at) => time.GetUtcNow() - at < Ttl;

    public TenantInfo? Find(string code)
    {
        if (_byCode.TryGetValue(code, out var c) && Fresh(c.At))
            return c.Value;
        using var db = catalog.CreateDbContext();
        var t = db
            .Tenant.AsNoTracking()
            .Where(x => x.TntCode == code.ToLowerInvariant())
            .Select(Projection)
            .FirstOrDefault();
        _byCode[code] = (t, time.GetUtcNow());
        return t;
    }

    public async Task<TenantInfo?> FindAsync(string code, CancellationToken ct = default)
    {
        if (_byCode.TryGetValue(code, out var c) && Fresh(c.At))
            return c.Value;
        await using var db = await catalog.CreateDbContextAsync(ct);
        var t = await db
            .Tenant.AsNoTracking()
            .Where(x => x.TntCode == code.ToLowerInvariant())
            .Select(Projection)
            .FirstOrDefaultAsync(ct);
        _byCode[code] = (t, time.GetUtcNow());
        return t;
    }

    public async Task<TenantInfo?> FindBySubdomainAsync(string sub, CancellationToken ct = default)
    {
        if (_bySub.TryGetValue(sub, out var c) && Fresh(c.At))
            return c.Value;
        await using var db = await catalog.CreateDbContextAsync(ct);
        var t = await db
            .Tenant.AsNoTracking()
            .Where(x => x.TntSubdomain == sub.ToLowerInvariant())
            .Select(Projection)
            .FirstOrDefaultAsync(ct);
        _bySub[sub] = (t, time.GetUtcNow());
        return t;
    }

    public async Task<IReadOnlyList<TenantInfo>> ListAsync(
        bool activeOnly = true,
        CancellationToken ct = default
    )
    {
        await using var db = await catalog.CreateDbContextAsync(ct);
        return await db
            .Tenant.AsNoTracking()
            .Where(x => !activeOnly || x.StatusView!.Status == TenantStatus.Active)
            .OrderBy(x => x.TntName)
            .Select(Projection)
            .ToListAsync(ct);
    }

    /// <summary>Estado da associação do utilizador à empresa (ACTIVE, SUSPENDED) ou nulo se não pertence.</summary>
    public async Task<string?> MembershipAsync(
        int tenantId,
        Guid userId,
        CancellationToken ct = default
    )
    {
        if (_members.TryGetValue((tenantId, userId), out var c) && Fresh(c.At))
            return c.Value;
        await using var db = await catalog.CreateDbContextAsync(ct);
        var s = await db
            .TenantMembership.AsNoTracking()
            .Where(m => m.TnmTntId == tenantId && m.TnmUsrId == userId)
            .Select(m => m.TnmStatus)
            .FirstOrDefaultAsync(ct);
        _members[(tenantId, userId)] = (s, time.GetUtcNow());
        return s;
    }

    /// <summary>Empresas ativas a que o utilizador tem acesso ativo.</summary>
    public async Task<IReadOnlyList<TenantInfo>> TenantsOfAsync(
        Guid userId,
        CancellationToken ct = default
    )
    {
        await using var db = await catalog.CreateDbContextAsync(ct);
        return await db
            .TenantMembership.AsNoTracking()
            .Where(m =>
                m.TnmUsrId == userId
                && m.TnmStatus == "ACTIVE"
                && m.Tenant.StatusView!.Status == TenantStatus.Active
            )
            .OrderBy(m => m.Tenant.TntName)
            .Select(m => m.Tenant)
            .Select(Projection)
            .ToListAsync(ct);
    }

    public void Invalidate()
    {
        _byCode.Clear();
        _bySub.Clear();
        _members.Clear();
    }

    private static readonly System.Linq.Expressions.Expression<
        Func<Tenant, TenantInfo>
    > Projection = t => new TenantInfo(
        t.TntId,
        t.TntCode,
        t.TntName,
        t.TntDbName,
        t.TntConnectionRef,
        t.StatusView != null ? t.StatusView.Status : TenantStatus.Provisioning,
        t.TntSubdomain,
        t.Branding != null ? t.Branding.TbrPrimaryColor : null,
        t.Branding != null ? t.Branding.TbrLogoUpdatedAt : null,
        t.Branding != null && t.Branding.TbrLogoMime != null,
        t.TntTimeZone,
        t.TntLocale,
        t.TntNif,
        t.TntDbServerVersion
    );
}
