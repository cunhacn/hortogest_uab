/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Ownership;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fss.Services;

/// <summary>UC-FSS-01 — compradores (fss.BUYER); o crédito é do <see cref="BuyerCreditService"/> (UC-FSS-09a) e o bloqueio é calculado (FSSR-003).</summary>
[UseCase("UC-FSS-01")]
[Owns(typeof(Buyer))]
public sealed class BuyerService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task<Buyer> CreateAsync(Buyer b, CancellationToken ct = default)
    {
        b.BuyCode = await NextCodeAsync(ct);
        Db.Buyer.Add(b);
        await SaveAsync(ct);
        return b;
    }

    public async Task<string> NextCodeAsync(CancellationToken ct = default)
    {
        var codes = await Db
            .Buyer.Where(b => b.BuyCode.StartsWith("C"))
            .Select(b => b.BuyCode)
            .ToListAsync(ct);
        var max = codes
            .Select(c => int.TryParse(c[1..], out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();
        return $"C{max + 1:D4}";
    }
}
