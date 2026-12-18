/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Shared;

/// <summary>Violação de uma regra de negócio identificada pelo seu código (ex.: FPL-009).</summary>
public sealed record RuleViolation(string RuleId, string Message);
