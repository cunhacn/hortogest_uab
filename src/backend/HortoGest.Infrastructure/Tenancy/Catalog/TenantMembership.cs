/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Tenancy.Catalog;

/// <summary>Associação utilizador global ↔ empresa (cat.TENANT_MEMBERSHIP).</summary>
public sealed class TenantMembership
{
    public int TnmId { get; set; }
    public int TnmTntId { get; set; }
    public Guid TnmUsrId { get; set; }
    public string TnmStatus { get; set; } = "ACTIVE";
    public bool TnmIsTenantAdmin { get; set; }
    public DateTime? TnmLastAccessAt { get; set; }
    public DateTime TnmCreatedAt { get; set; }
    public Guid? TnmCreatedBy { get; set; }
    public DateTime? TnmUpdatedAt { get; set; }
    public Guid? TnmUpdatedBy { get; set; }
    public int TnmRowVersion { get; set; }
    public Tenant Tenant { get; set; } = null!;
}
