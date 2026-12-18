/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Shared;

/// <summary>Exceção de domínio que transporta as violações de regras.</summary>
public sealed class DomainException(IReadOnlyList<RuleViolation> violations)
    : Exception(string.Join(" ", violations.Select(v => $"{v.RuleId}: {v.Message}")))
{
    public IReadOnlyList<RuleViolation> Violations { get; } = violations;

    public static void ThrowIfAny(IReadOnlyList<RuleViolation> violations)
    {
        if (violations.Count > 0)
            throw new DomainException(violations);
    }
}
