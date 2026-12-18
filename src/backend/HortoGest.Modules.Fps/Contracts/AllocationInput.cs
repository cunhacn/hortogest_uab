/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fps.Contracts;

public sealed record AllocationInput(
    string AllocationType,
    Guid? SupportBoatUid,
    int? EmployeeId,
    int FishId,
    decimal Boxes,
    string? Remarks
);
