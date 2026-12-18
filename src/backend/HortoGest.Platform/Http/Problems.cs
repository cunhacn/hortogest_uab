/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace HortoGest.Platform.Http;

/// <summary>Respostas de erro no formato Problem Details (RFC 9457) com as regras violadas (ruleId).</summary>
public static class Problems
{
    public static IResult Rules(
        IReadOnlyList<RuleViolation> violations,
        int status = StatusCodes.Status422UnprocessableEntity
    ) =>
        Results.Problem(
            new ProblemDetails
            {
                Status = status,
                Title =
                    violations.Count == 1 ? violations[0].Message : "Regras de negócio violadas.",
                Type = "https://hortogest.ao/problems/rule-violation",
                Extensions =
                {
                    ["violations"] = violations
                        .Select(v => new { ruleId = v.RuleId, message = v.Message })
                        .ToArray(),
                },
            }
        );

    public static IResult Rule(
        string ruleId,
        string message,
        int status = StatusCodes.Status422UnprocessableEntity
    ) => Rules([new(ruleId, message)], status);

    public static IResult NotFound(string what) =>
        Results.Problem(statusCode: 404, title: $"{what} não encontrado(a).");

    public static IResult Conflict(string message) =>
        Results.Problem(
            statusCode: 409,
            title: message,
            type: "https://hortogest.ao/problems/conflict"
        );
}
