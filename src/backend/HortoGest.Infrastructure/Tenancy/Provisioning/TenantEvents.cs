/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json;
using HortoGest.Infrastructure.Tenancy.Catalog;

namespace HortoGest.Infrastructure.Tenancy.Provisioning;

/// <summary>Registo das operações sobre as empresas (cat.TENANT_EVENT): técnico, escrito por todos os serviços do catálogo.</summary>
public static class TenantEvents
{
    public static async Task AddAsync(
        CatalogDbContext db,
        int? tenantId,
        Guid? by,
        string action,
        object details,
        CancellationToken ct
    )
    {
        db.TenantEvent.Add(
            new TenantEvent
            {
                TneTntId = tenantId,
                TneUsrId = by,
                TneAction = action,
                TneDetails = JsonSerializer.Serialize(details),
            }
        );
        await db.SaveChangesAsync(ct);
    }
}
