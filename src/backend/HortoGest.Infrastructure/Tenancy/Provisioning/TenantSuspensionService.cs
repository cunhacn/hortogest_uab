/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Ownership;
using HortoGest.Infrastructure.Tenancy.Catalog;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Infrastructure.Tenancy.Provisioning;

/// <summary>UC-CAT-05 — suspender e reativar uma empresa (cat.COMPANY_SUSPENSION); o estado da empresa é derivado (vw_tenant_status).</summary>
[UseCase("UC-CAT-05")]
[Owns(typeof(CompanySuspension))]
public sealed class TenantSuspensionService(
    IDbContextFactory<CatalogDbContext> catalog,
    TenantStore store
)
{
    public async Task SetStatusAsync(
        int tenantId,
        bool active,
        string? reason,
        Guid? by,
        CancellationToken ct = default
    )
    {
        await using var db = await catalog.CreateDbContextAsync(ct);
        var status = await db
            .VwTenantStatus.AsNoTracking()
            .Where(s => s.TntId == tenantId)
            .Select(s => s.Status)
            .FirstOrDefaultAsync(ct)
            ?? throw new ProvisioningException("CATR-005", "Empresa inexistente.");
        if (status is not (TenantStatus.Active or TenantStatus.Suspended))
            throw new ProvisioningException(
                "CATR-005",
                $"Não é possível {(active ? "reativar" : "suspender")} uma empresa no estado {status}."
            );
        var open = await db.CompanySuspension.FirstOrDefaultAsync(
            s => s.TsuTntId == tenantId && s.TsuReactivatedAt == null,
            ct
        );
        if (active)
        {
            if (open is null)
                return;
            open.TsuReactivatedAt = DateTime.UtcNow;
            open.TsuReactivatedBy = by;
            open.TsuUpdatedBy = by;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(reason))
                throw new ProvisioningException("CATR-005", "Indique o motivo da suspensão.");
            if (open is not null)
                return;
            db.CompanySuspension.Add(
                new CompanySuspension
                {
                    TsuTntId = tenantId,
                    TsuReason = reason.Trim(),
                    TsuSuspendedBy = by,
                    TsuCreatedBy = by,
                }
            );
        }
        await db.SaveAsOwnerAsync(GetType(), ct);
        await TenantEvents.AddAsync(
            db,
            tenantId,
            by,
            active ? "RESUME" : "SUSPEND",
            new { reason },
            ct
        );
        store.Invalidate();
    }
}
