/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Modules.Fss.Services;

/// <summary>Quem emite: utilizador e, no POS, o dispositivo (séries por dispositivo, FSSR-004).</summary>
public sealed record IssueContext(
    Guid OperatorUserId,
    Device? Device,
    IReadOnlySet<string> Roles,
    bool AllowClientTime = false
);
