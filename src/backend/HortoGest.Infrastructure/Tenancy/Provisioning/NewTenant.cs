/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Tenancy.Provisioning;

public sealed record NewTenant(
    string Code,
    string Name,
    string? LegalName = null,
    string? Nif = null,
    string? Subdomain = null,
    string? DbName = null,
    string? PrimaryColor = null,
    string? ConnectionRef = null,
    NewTenantUser? Admin = null,
    string? ServerVersion = null
);
