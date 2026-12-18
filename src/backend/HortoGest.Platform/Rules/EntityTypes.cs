/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Reflection;
using HortoGest.Infrastructure.Data.Entities.Fps;

namespace HortoGest.Platform.Rules;

/// <summary>Nome da classe EF de uma tabela do modelo (VESSEL_PARTNERS → VesselPartners), como no scaffolding.</summary>
public static class EntityTypes
{
    private static readonly Assembly Asm = typeof(Vessel).Assembly;

    /// <summary>Classes das entidades por nome; estão em HortoGest.Infrastructure.Data.Entities.&lt;subsistema&gt;.</summary>
    private static readonly Dictionary<string, Type> ByName = Asm.GetTypes()
        .Where(t =>
            t.IsClass
            && t.Namespace?.StartsWith(
                "HortoGest.Infrastructure.Data.Entities",
                StringComparison.Ordinal
            ) == true
        )
        .GroupBy(t => t.Name)
        .ToDictionary(g => g.Key, g => g.First());

    public static Type? Of(string table) => ByName.GetValueOrDefault(Pascal(table));

    public static string Pascal(string column) =>
        string.Concat(
            column.ToLowerInvariant().Split('_').Select(p => char.ToUpperInvariant(p[0]) + p[1..])
        );
}
