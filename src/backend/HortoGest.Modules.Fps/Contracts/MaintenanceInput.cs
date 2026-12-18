/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fps.Contracts;

public sealed record MaintenanceInput(
    string MaintenanceType,
    int? SupplierCompanyId,
    int? LocationPortId,
    string? WorkOrderNo,
    decimal? EngineHours,
    DateOnly? NextDueDate,
    decimal? NextDueEngineHours,
    int? ResponsibleEmployeeId,
    string? Result,
    IReadOnlyList<MaintenanceLineInput>? Lines
);
