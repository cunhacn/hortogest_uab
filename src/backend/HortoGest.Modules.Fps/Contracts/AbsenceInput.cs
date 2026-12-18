/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fps.Contracts;

public sealed record AbsenceInput(
    string AbsenceType,
    DateOnly StartDate,
    DateOnly EndDate,
    string? Remarks
);
