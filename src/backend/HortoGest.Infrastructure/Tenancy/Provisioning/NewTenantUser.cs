/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Tenancy.Provisioning;

/// <summary>Utilizador a associar a uma empresa. Se o nome já existir no catálogo, é associado (o e-mail tem de coincidir).</summary>
public sealed record NewTenantUser(
    string Username,
    string Email,
    string DisplayName,
    string? Password,
    IReadOnlyList<string>? Roles = null
);
