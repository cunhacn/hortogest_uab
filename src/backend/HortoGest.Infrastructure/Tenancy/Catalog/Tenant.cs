/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Tenancy.Catalog;

/// <summary>Empresa (cat.TENANT). Modelo "Tenant Catalog" — uma base de dados por empresa (ADR-019).</summary>
public sealed class Tenant
{
    public int TntId { get; set; }
    public string TntCode { get; set; } = "";
    public string TntName { get; set; } = "";
    public string? TntLegalName { get; set; }
    public string? TntNif { get; set; }
    public string TntCountryCode { get; set; } = "AO";
    public string? TntSubdomain { get; set; }
    public string TntDbName { get; set; } = "";

    /// <summary>Versão do servidor MySQL (opcional; omissão: a da configuração).</summary>
    public string? TntDbServerVersion { get; set; }
    public string? TntConnectionRef { get; set; }
    public string TntTimeZone { get; set; } = "Africa/Luanda";
    public string TntLocale { get; set; } = "pt-AO";
    public DateTime? TntProvisionedAt { get; set; }
    public DateTime TntCreatedAt { get; set; }
    public Guid? TntCreatedBy { get; set; }
    public DateTime? TntUpdatedAt { get; set; }
    public Guid? TntUpdatedBy { get; set; }
    public int TntRowVersion { get; set; }

    /// <summary>Erro do último aprovisionamento falhado (a empresa fica FAILED até novo aprovisionamento).</summary>
    public string? TntProvisionError { get; set; }

    /// <summary>Data/hora em que a empresa foi arquivada.</summary>
    public DateTime? TntArchivedAt { get; set; }
    public List<TenantMembership> Members { get; set; } = [];

    /// <summary>Logótipo e cor (UC-CAT-04).</summary>
    public CompanyBranding? Branding { get; set; }

    /// <summary>Suspensões e reativações (UC-CAT-05).</summary>
    public List<CompanySuspension> Suspensions { get; set; } = [];

    /// <summary>Estado derivado (vista cat.vw_tenant_status, ADR-053).</summary>
    public VwTenantStatus? StatusView { get; set; }
}
