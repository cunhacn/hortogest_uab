/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fps.Contracts;

public sealed record MaintenanceLineInput(
    string ItemType,
    string Description,
    int? EquipmentId,
    decimal Quantity,
    string UomCode,
    decimal UnitCost,
    string Currency
);
