/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Infrastructure.Ownership;

/// <summary>Gravação em nome de um serviço dono, para os serviços que criam os seus próprios contextos (catálogo).</summary>
public static class OwnedSave
{
    public static async Task<int> SaveAsOwnerAsync(
        this DbContext db,
        Type owner,
        CancellationToken ct = default
    )
    {
        using (OwnerScope.Enter(owner))
            return await db.SaveChangesAsync(ct);
    }
}
