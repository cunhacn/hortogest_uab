/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Tenancy.Catalog;

/// <summary>cat.COMPANY_SUSPENSION — suspensão e reativação de uma empresa (UC-CAT-05); suspensa enquanto não houver reativação.</summary>
public sealed class CompanySuspension
{
    public int TsuId { get; set; }
    public int TsuTntId { get; set; }
    public string TsuReason { get; set; } = "";
    public DateTime TsuSuspendedAt { get; set; }
    public Guid? TsuSuspendedBy { get; set; }
    public DateTime? TsuReactivatedAt { get; set; }
    public Guid? TsuReactivatedBy { get; set; }
    public DateTime TsuCreatedAt { get; set; }
    public Guid? TsuCreatedBy { get; set; }
    public DateTime? TsuUpdatedAt { get; set; }
    public Guid? TsuUpdatedBy { get; set; }
    public int TsuRowVersion { get; set; }
    public Tenant Tenant { get; set; } = null!;
}
