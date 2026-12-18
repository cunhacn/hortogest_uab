/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Ems.Contracts;

public sealed record AdvanceInput(
    int EmployeeId,
    DateOnly Date,
    decimal Amount,
    string? Reason,
    string? Method
);
