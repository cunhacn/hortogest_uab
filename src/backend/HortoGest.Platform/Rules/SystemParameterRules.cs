/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.RegularExpressions;
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Platform.Rules;

/// <summary>PLT-RF-005: o valor de um parâmetro respeita o tipo.</summary>
public sealed partial class SystemParameterRules : EntityRule<SystemParameter>
{
    [GeneratedRegex("^-?[0-9]+$")]
    private static partial Regex Int();

    [GeneratedRegex("^-?[0-9]+([.][0-9]+)?$")]
    private static partial Regex Dec();

    public static bool Valid(string type, string value) =>
        type switch
        {
            "INT" => Int().IsMatch(value),
            "DECIMAL" => Dec().IsMatch(value),
            "BOOL" => value is "true" or "false",
            _ => true,
        };

    protected override ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<SystemParameter> e,
        CancellationToken ct
    )
    {
        if (
            e.State is EntityState.Added or EntityState.Modified
            && !Valid(e.Entity.ParDataType, e.Entity.ParValue)
        )
            ctx.Fail(
                "PLT-RF-005",
                $"Valor inválido para um parâmetro do tipo {e.Entity.ParDataType}."
            );
        return ValueTask.CompletedTask;
    }
}
