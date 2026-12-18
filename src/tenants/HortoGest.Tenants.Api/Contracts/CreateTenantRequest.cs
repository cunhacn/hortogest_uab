/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Tenants.Api.Contracts;

public sealed record CreateTenantRequest(
    string Code,
    string Name,
    string? LegalName,
    string? Nif,
    string? Subdomain,
    string? PrimaryColor,
    string AdminUsername,
    string AdminEmail,
    string AdminDisplayName,
    string? AdminPassword,
    string? ServerVersion = null
);
