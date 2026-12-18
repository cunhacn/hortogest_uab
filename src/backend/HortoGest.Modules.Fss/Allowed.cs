/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Platform.Security;

namespace HortoGest.Modules.Fss;

/// <summary>Papéis que emitem documentos e recebem no POS (FSS-RF-003, FSS-RF-006).</summary>
internal static class Allowed
{
    public static readonly string[] Sellers =
    [
        Roles.SalesOperator,
        Roles.Finance,
        Roles.Management,
    ];

    public static bool Sell(IReadOnlySet<string> roles) => Sellers.Any(roles.Contains);
}
