/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Tenants.Api.Contracts;

public sealed record UpdateTenantRequest(string Name, string? LegalName, string? Nif, string? Subdomain, string? PrimaryColor);
