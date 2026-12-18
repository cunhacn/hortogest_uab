/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Infrastructure.Ownership;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Platform.Admin;

/// <summary>
/// UC-PLT-06 — integrações externas (plt.EXTERNAL_API_CONFIG): configuração e estado de cada serviço externo (AGT,
/// Open-Meteo). As tarefas que usam um serviço comunicam-lhe aqui o resultado da última chamada.
/// </summary>
[UseCase("UC-PLT-06")]
[Owns(typeof(ExternalApiConfig))]
public sealed class ExternalApiConfigService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task ReportAsync(
        string code,
        bool ok,
        string? error = null,
        CancellationToken ct = default
    )
    {
        var c = await Db.ExternalApiConfig.FirstOrDefaultAsync(x => x.ExaCode == code, ct);
        if (c is null)
            return;
        if (ok)
            c.ExaLastSuccessAt = DateTime.UtcNow;
        else
            c.ExaLastError = error is { Length: > 500 } e ? e[..500] : error;
        await SaveAsync(ct);
    }
}
