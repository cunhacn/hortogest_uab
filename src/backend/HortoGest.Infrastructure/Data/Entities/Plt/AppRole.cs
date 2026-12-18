/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Ems;

namespace HortoGest.Infrastructure.Data.Entities.Plt;

/// <summary>
/// Papéis — Papéis de acesso (RBAC) transversais aos subsistemas.
/// </summary>
public partial class AppRole
{
    /// <summary>
    /// Código do papel (ADMIN, MANAGEMENT, FLEET_MANAGER, MASTER, SALES_OPERATOR, FINANCE, ACCOUNTANT, PARTNER).
    /// </summary>
    public string RolCode { get; set; } = null!;

    /// <summary>
    /// Designação.
    /// </summary>
    public string RolName { get; set; } = null!;

    /// <summary>
    /// Âmbito do papel.
    /// </summary>
    public string RolDescription { get; set; } = null!;

    public virtual ICollection<ApprovalRule> ApprovalRule { get; set; } = new List<ApprovalRule>();

    public virtual ICollection<ExpenseApproval> ExpenseApproval { get; set; } =
        new List<ExpenseApproval>();

    public virtual ICollection<UserRole> UserRole { get; set; } = new List<UserRole>();
}
