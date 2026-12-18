/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Globalization;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Infrastructure;

/// <summary>Leitura dos parâmetros das regras de negócio (core.SYSTEM_PARAMETER, PLT-RF-005).</summary>
public sealed class SystemParameters(HortoGestDbContext db)
{
    public async Task<int> IntAsync(string code, int fallback, CancellationToken ct = default)
    {
        var v = await db
            .SystemParameter.Where(p => p.ParCode == code)
            .Select(p => p.ParValue)
            .FirstOrDefaultAsync(ct);
        return int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i)
            ? i
            : fallback;
    }

    public async Task<decimal> DecimalAsync(
        string code,
        decimal fallback,
        CancellationToken ct = default
    )
    {
        var v = await db
            .SystemParameter.Where(p => p.ParCode == code)
            .Select(p => p.ParValue)
            .FirstOrDefaultAsync(ct);
        return decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out var d)
            ? d
            : fallback;
    }

    /// <summary>Parâmetro obrigatório (sem valor no código): falta ou valor inválido é uma violação da regra indicada.</summary>
    public async Task<decimal> RequiredDecimalAsync(
        string code,
        string ruleId,
        CancellationToken ct = default
    )
    {
        var v = await db
            .SystemParameter.Where(p => p.ParCode == code)
            .Select(p => p.ParValue)
            .FirstOrDefaultAsync(ct);
        return decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out var d)
            ? d
            : throw new DomainException([
                new RuleViolation(
                    ruleId,
                    $"Parâmetro {code} em falta ou inválido (Administração → Parâmetros)."
                ),
            ]);
    }

    public async Task<string> TextAsync(
        string code,
        string fallback,
        CancellationToken ct = default
    ) =>
        await db
            .SystemParameter.Where(p => p.ParCode == code)
            .Select(p => p.ParValue)
            .FirstOrDefaultAsync(ct)
            is { Length: > 0 } v
            ? v
            : fallback;
}
