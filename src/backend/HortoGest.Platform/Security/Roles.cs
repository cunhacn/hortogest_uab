/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Platform.Security;

/// <summary>Papéis RBAC (plt.APP_ROLE).</summary>
public static class Roles
{
    public const string Admin = "ADMIN",
        Management = "MANAGEMENT",
        FleetManager = "FLEET_MANAGER",
        Master = "MASTER",
        SalesOperator = "SALES_OPERATOR",
        Finance = "FINANCE",
        Accountant = "ACCOUNTANT",
        Partner = "PARTNER";

    public static readonly string[] All =
    [
        Admin,
        Management,
        FleetManager,
        Master,
        SalesOperator,
        Finance,
        Accountant,
        Partner,
    ];
}
