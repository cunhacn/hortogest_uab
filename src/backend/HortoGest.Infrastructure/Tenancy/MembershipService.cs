/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Identity;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Infrastructure.Persistence;
using HortoGest.Infrastructure.Tenancy.Catalog;
using HortoGest.Infrastructure.Tenancy.Provisioning;
using HortoGest.Infrastructure.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Infrastructure.Tenancy;

/// <summary>
/// UC-CAT-06 — pertença dos utilizadores às empresas (cat.TENANT_MEMBERSHIP, ADR-022). O perfil local e os papéis na
/// base da empresa são do <see cref="TenantUserService"/> (UC-PLT-02), que este serviço chama ao convidar um utilizador.
/// </summary>
[UseCase("UC-CAT-06")]
[Owns(typeof(TenantMembership))]
public sealed class MembershipService(
    IDbContextFactory<CatalogDbContext> catalog,
    TenantStore store,
    TenantConnections connections,
    UserManager<AppIdentityUser> users,
    OwnershipInterceptor ownership
)
{
    public async Task AddAsync(
        int tenantId,
        Guid userId,
        bool tenantAdmin = false,
        Guid? by = null,
        CancellationToken ct = default
    )
    {
        await using var db = await catalog.CreateDbContextAsync(ct);
        var m = await db.TenantMembership.FirstOrDefaultAsync(
            x => x.TnmTntId == tenantId && x.TnmUsrId == userId,
            ct
        );
        if (m is null)
            db.TenantMembership.Add(
                new TenantMembership
                {
                    TnmTntId = tenantId,
                    TnmUsrId = userId,
                    TnmIsTenantAdmin = tenantAdmin,
                    TnmCreatedBy = by,
                }
            );
        else
        {
            m.TnmStatus = "ACTIVE";
            m.TnmIsTenantAdmin |= tenantAdmin;
            m.TnmUpdatedBy = by;
        }
        await db.SaveAsOwnerAsync(GetType(), ct);
        store.Invalidate();
    }

    public async Task SetStatusAsync(
        int tenantId,
        Guid userId,
        bool active,
        Guid? by = null,
        CancellationToken ct = default
    )
    {
        await using var db = await catalog.CreateDbContextAsync(ct);
        foreach (
            var m in await db
                .TenantMembership.Where(x => x.TnmTntId == tenantId && x.TnmUsrId == userId)
                .ToListAsync(ct)
        )
        {
            m.TnmStatus = active ? "ACTIVE" : "SUSPENDED";
            m.TnmUpdatedBy = by;
        }
        await db.SaveAsOwnerAsync(GetType(), ct);
        store.Invalidate();
    }

    public async Task RemoveAsync(int tenantId, Guid userId, CancellationToken ct = default)
    {
        await using var db = await catalog.CreateDbContextAsync(ct);
        db.TenantMembership.RemoveRange(
            await db
                .TenantMembership.Where(x => x.TnmTntId == tenantId && x.TnmUsrId == userId)
                .ToListAsync(ct)
        );
        await db.SaveAsOwnerAsync(GetType(), ct);
        store.Invalidate();
    }

    /// <summary>Último acesso do utilizador à empresa (entrada com sucesso).</summary>
    public async Task TouchAsync(int tenantId, Guid userId, CancellationToken ct = default)
    {
        await using var db = await catalog.CreateDbContextAsync(ct);
        foreach (
            var m in await db
                .TenantMembership.Where(x => x.TnmTntId == tenantId && x.TnmUsrId == userId)
                .ToListAsync(ct)
        )
            m.TnmLastAccessAt = DateTime.UtcNow;
        await db.SaveAsOwnerAsync(GetType(), ct);
    }

    public async Task<int> CountTenantsAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await catalog.CreateDbContextAsync(ct);
        return await db.TenantMembership.CountAsync(x => x.TnmUsrId == userId, ct);
    }

    /// <summary>
    /// Convida um utilizador para a empresa (CATR-002): cria-o no catálogo se não existir (palavra-passe obrigatória) ou
    /// associa o existente (e-mail igual); pede ao <see cref="TenantUserService"/> o perfil local com os papéis e regista a pertença.
    /// </summary>
    public async Task<Guid> AddUserAsync(
        TenantInfo tenant,
        NewTenantUser u,
        bool tenantAdmin,
        Guid? by,
        CancellationToken ct = default
    )
    {
        var identity = await users.FindByNameAsync(u.Username);
        var created = false;
        if (identity is null)
        {
            if (string.IsNullOrEmpty(u.Password))
                throw new ProvisioningException(
                    "CATR-002",
                    "Utilizador novo: indique a palavra-passe inicial."
                );
            identity = new AppIdentityUser
            {
                Id = Guid.CreateVersion7(),
                UserName = u.Username,
                Email = u.Email,
                EmailConfirmed = true,
                LockoutEnabled = true,
            };
            var r = await users.CreateAsync(identity, u.Password);
            if (!r.Succeeded)
                throw new ProvisioningException(
                    "CATR-002",
                    string.Join(" ", r.Errors.Select(e => e.Description))
                );
            created = true;
        }
        else if (!string.Equals(identity.Email, u.Email, StringComparison.OrdinalIgnoreCase))
            throw new ProvisioningException(
                "CATR-002",
                "Já existe um utilizador com esse nome e outro e-mail."
            );
        try
        {
            await using var tdb = new HortoGestDbContext(
                new DbContextOptionsBuilder<HortoGestDbContext>()
                    .UseTarget(connections.For(tenant))
                    .AddInterceptors(ownership)
                    .Options
            );
            await new TenantUserService(tdb).EnsureAsync(
                identity.Id,
                u.Username,
                u.DisplayName,
                identity.Email!,
                u.Roles ?? [],
                by,
                ct
            );
        }
        catch
        {
            if (created)
                await users.DeleteAsync(identity);
            throw;
        }
        await AddAsync(tenant.Id, identity.Id, tenantAdmin, by, ct);
        await using (var db = await catalog.CreateDbContextAsync(ct))
            await TenantEvents.AddAsync(
                db,
                tenant.Id,
                by,
                tenantAdmin ? "ADD_ADMIN" : "ADD_USER",
                new { u.Username, created },
                ct
            );
        return identity.Id;
    }
}
