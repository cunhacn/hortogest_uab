/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Ems;

/// <summary>Regra de aprovação (approval_rule) em cêntimos: categoria nula = todas.</summary>
public sealed record ApprovalRuleSpec(int? Category, long Min, long? Max, string Role, int Level);
