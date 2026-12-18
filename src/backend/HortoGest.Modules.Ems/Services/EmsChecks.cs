/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Ems;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Ems;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Ems.Services;

/// <summary>Consultas do EMS usadas pelas regras da gravação e pelos serviços.</summary>
public static class EmsChecks
{
    /// <summary>EMSR-003: níveis de aprovação de uma despesa pelas regras de aprovação ativas.</summary>
    public static async Task<IReadOnlyList<ApprovalLevel>> LevelsAsync(
        HortoGestDbContext db,
        decimal amountAoa,
        int category,
        CancellationToken ct = default
    )
    {
        var rules = await db
            .ApprovalRule.AsNoTracking()
            .Where(r => r.AprIsActive)
            .OrderBy(r => r.AprId)
            .Select(r => new
            {
                r.AprExcId,
                r.AprMinAmountAoa,
                r.AprMaxAmountAoa,
                r.AprApproverRole,
                r.AprApprovalLevel,
            })
            .ToListAsync(ct);
        return EmsRules.ApprovalLevels(
            EmsRules.Cents(amountAoa),
            category,
            rules.Select(r => new ApprovalRuleSpec(
                r.AprExcId,
                EmsRules.Cents(r.AprMinAmountAoa),
                r.AprMaxAmountAoa is { } m ? EmsRules.Cents(m) : null,
                r.AprApproverRole,
                r.AprApprovalLevel
            ))
        );
    }

    /// <summary>Estado derivado da despesa (VW_EXPENSE_STATUS, ADR-EMS-01).</summary>
    public static async Task<string?> StatusAsync(
        HortoGestDbContext db,
        Guid expense,
        CancellationToken ct = default
    ) =>
        await db
            .VwExpenseStatus.AsNoTracking()
            .Where(s => s.ExpUid == expense)
            .Select(s => s.Status)
            .FirstOrDefaultAsync(ct);

    /// <summary>Estado derivado completo da despesa (nível aprovado, decisão, pago, validação AGT).</summary>
    public static Task<VwExpenseStatus?> StatusViewAsync(
        HortoGestDbContext db,
        Guid expense,
        CancellationToken ct = default
    ) => db.VwExpenseStatus.AsNoTracking().FirstOrDefaultAsync(s => s.ExpUid == expense, ct);

    /// <summary>EMSR-005: taxa do BNA mais recente até 7 dias antes da data (1 em kwanzas).</summary>
    public static async Task<decimal?> RateAsync(
        HortoGestDbContext db,
        string cur,
        DateOnly date,
        CancellationToken ct = default
    ) =>
        cur == "AOA"
            ? 1
            : await db
                .ExchangeRate.AsNoTracking()
                .Where(r =>
                    r.ExrFromCurCode == cur
                    && r.ExrToCurCode == "AOA"
                    && r.ExrRateDate <= date
                    && r.ExrRateDate >= date.AddDays(-7)
                )
                .OrderByDescending(r => r.ExrRateDate)
                .Select(r => (decimal?)r.ExrRate)
                .FirstOrDefaultAsync(ct);
}
