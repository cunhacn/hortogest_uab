/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Ownership;

namespace HortoGest.Modules.Ems.Services;

/// <summary>UC-EMS-05c — limites e níveis de aprovação (ems.APPROVAL_RULE, EMSR-003).</summary>
[UseCase("UC-EMS-05c")]
[Owns(typeof(ApprovalRule))]
public sealed class ApprovalRuleService(HortoGestDbContext db) : OwnerService(db) { }
