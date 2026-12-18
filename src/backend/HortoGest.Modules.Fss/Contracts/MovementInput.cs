/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fss.Contracts;

public sealed record MovementInput(
    int ProductId,
    string Type,
    decimal Boxes,
    string? Reason,
    int? EmployeeId,
    Guid? SupportBoatUid
);
