/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Ems.Contracts;

public sealed record ApprovalRuleInput(
    int? CategoryId,
    decimal MinAmountAoa,
    decimal? MaxAmountAoa,
    string ApproverRole,
    short ApprovalLevel,
    bool IsActive = true
);
