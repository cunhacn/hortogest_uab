/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Tenants.Api.Contracts;

public sealed record AddUserRequest(
    string Username,
    string Email,
    string DisplayName,
    string? Password,
    bool Admin,
    string[]? Roles
);
