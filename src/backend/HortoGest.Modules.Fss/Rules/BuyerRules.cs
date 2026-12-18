/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.RegularExpressions;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fss.Rules;

/// <summary>Compradores: nome e telefone (FSS-RF-001) e autorização de crédito (FSSR-012, FSS-RF-013).</summary>
public sealed partial class BuyerRules : EntityRule<Buyer>
{
    [GeneratedRegex("^[+][1-9][0-9]{7,14}$")]
    private static partial Regex Phone();

    protected override ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<Buyer> e,
        CancellationToken ct
    )
    {
        if (!e.Writing())
            return ValueTask.CompletedTask;
        var b = e.Entity;
        if (string.IsNullOrWhiteSpace(b.BuyFullName))
            ctx.Fail("FSS-RF-001", "Indique o nome do comprador.");
        if (!ValidPhone(b.BuyPhone1) || !ValidPhone(b.BuyPhone2))
            ctx.Fail("FSS-RF-001", "Telefone em formato internacional (ex.: +244923000000).");
        return ValueTask.CompletedTask;
    }

    public static bool ValidPhone(string? phone) =>
        string.IsNullOrEmpty(phone) || Phone().IsMatch(phone);
}
