/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Tenancy.Catalog;

/// <summary>cat.COMPANY_BRANDING — logótipo e cor principal da empresa (UC-CAT-04).</summary>
public sealed class CompanyBranding
{
    public int TbrId { get; set; }
    public int TbrTntId { get; set; }
    public string? TbrPrimaryColor { get; set; }
    public byte[]? TbrLogo { get; set; }
    public string? TbrLogoMime { get; set; }
    public DateTime? TbrLogoUpdatedAt { get; set; }
    public DateTime TbrCreatedAt { get; set; }
    public Guid? TbrCreatedBy { get; set; }
    public DateTime? TbrUpdatedAt { get; set; }
    public Guid? TbrUpdatedBy { get; set; }
    public int TbrRowVersion { get; set; }
    public Tenant Tenant { get; set; } = null!;
}
