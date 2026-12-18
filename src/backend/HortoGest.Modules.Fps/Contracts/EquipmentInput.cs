/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fps.Contracts;

public sealed record EquipmentInput(
    int EquipmentTypeId,
    int? GearTypeId,
    string Name,
    string? Manufacturer,
    string? Model,
    string? SerialNo,
    DateOnly? InstallDate,
    decimal TotalCost,
    string? Currency,
    string Status,
    DateOnly? NextInspectionDate,
    string? Remarks,
    bool IsActive = true
);
