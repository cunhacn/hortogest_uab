/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;
using HortoGest.Domain.Shared;

namespace HortoGest.Platform.Sync.Contracts;

public sealed record MutationResult(
    Guid MutationUid,
    string Status,
    int? ServerVersion,
    JsonObject? Row,
    IReadOnlyList<RuleViolation> RuleViolations,
    IReadOnlyList<string> Conflicts
);
