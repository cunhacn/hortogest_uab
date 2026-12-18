/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Ownership;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Ems.Services;

/// <summary>UC-EMS-07 — tabela do IRT por escalões (ems.IRT_BRACKET), usada pelo processamento de remunerações.</summary>
[UseCase("UC-EMS-07")]
[Owns(typeof(IrtBracket))]
public sealed class IrtTableService(HortoGestDbContext db) : OwnerService(db)
{
    /// <summary>Substitui a tabela que entra em vigor na data (a anterior só sai se a nova for válida: IrtBracketRules).</summary>
    public async Task ReplaceAsync(
        DateOnly validFrom,
        IEnumerable<IrtBracket> brackets,
        CancellationToken ct = default
    )
    {
        Db.IrtBracket.RemoveRange(
            await Db.IrtBracket.Where(x => x.ItbValidFrom == validFrom).ToListAsync(ct)
        );
        foreach (var b in brackets)
        {
            b.ItbValidFrom = validFrom;
            Db.IrtBracket.Add(b);
        }
        await SaveAsync(ct);
    }
}
