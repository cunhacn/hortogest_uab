/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Platform.Admin.Contracts;

public sealed record UpdateUserRequest(
    string DisplayName,
    string Email,
    string? Phone,
    int? EmployeeId,
    bool IsActive,
    IReadOnlyList<RoleAssignment> Roles
);
