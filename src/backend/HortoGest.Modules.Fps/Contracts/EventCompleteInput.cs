/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fps.Contracts;

public sealed record EventCompleteInput(
    DateTime? EndAt,
    decimal? CostImpact,
    bool ReturnToOperational,
    string? Result,
    DateOnly? NextDueDate
);
