/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Ownership;

namespace HortoGest.Platform.Admin;

/// <summary>UC-PLT-05 — parâmetros das regras de negócio (core.SYSTEM_PARAMETER); o valor é validado pelo tipo (SystemParameterRules).</summary>
[UseCase("UC-PLT-05")]
[Owns(typeof(SystemParameter))]
public sealed class SystemParameterService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task<SystemParameter?> SetAsync(
        string code,
        string value,
        int? expectedVersion,
        CancellationToken ct = default
    )
    {
        var p = await Db.SystemParameter.FindAsync([code], ct);
        if (p is null)
            return null;
        if (expectedVersion is { } v && v != p.ParRowVersion)
            throw new Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException(
                "O parâmetro foi alterado por outra pessoa."
            );
        p.ParValue = value;
        await SaveAsync(ct);
        return p;
    }
}
