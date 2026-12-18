/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Platform.Rules;

/// <summary>PLTR-004: a auditoria é só de acréscimo.</summary>
public sealed class AuditLogRules : EntityRule<AuditLog>
{
    protected override ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<AuditLog> e,
        CancellationToken ct
    )
    {
        if (e.State is EntityState.Modified or EntityState.Deleted)
            ctx.Fail(
                "PLTR-004",
                "AUDIT_LOG é só de acréscimo (alteração e eliminação não permitidas)."
            );
        return ValueTask.CompletedTask;
    }
}
