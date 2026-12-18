/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Ems.Contracts;

public sealed record RecurringInput(
    string Name,
    int CategoryId,
    int CostCenterId,
    int? SupplierId,
    decimal Amount,
    string? Currency,
    string Frequency,
    DateOnly NextDueDate,
    int? VesselId,
    string? Description,
    DateOnly? EndDate,
    bool IsActive = true
);
