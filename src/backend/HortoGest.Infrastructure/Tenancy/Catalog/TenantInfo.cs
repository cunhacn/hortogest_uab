/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Tenancy.Catalog;

/// <summary>Vista imutável de uma empresa usada em cada pedido (sem o logótipo).</summary>
public sealed record TenantInfo(
    int Id,
    string Code,
    string Name,
    string DbName,
    string? ConnectionRef,
    string Status,
    string? Subdomain,
    string? PrimaryColor,
    DateTime? LogoUpdatedAt,
    bool HasLogo,
    string TimeZone,
    string Locale,
    string? Nif,
    string? DbServerVersion = null
)
{
    public bool IsActive => Status == TenantStatus.Active;
    public string LogoUrl =>
        HasLogo ? $"/tenant/{Code}/logo?v={LogoUpdatedAt?.Ticks ?? 0}" : "/logo.svg";

    public static TenantInfo From(Tenant t, string status) =>
        new(
            t.TntId,
            t.TntCode,
            t.TntName,
            t.TntDbName,
            t.TntConnectionRef,
            status,
            t.TntSubdomain,
            t.Branding?.TbrPrimaryColor,
            t.Branding?.TbrLogoUpdatedAt,
            t.Branding?.TbrLogoMime is not null,
            t.TntTimeZone,
            t.TntLocale,
            t.TntNif,
            t.TntDbServerVersion
        );
}
