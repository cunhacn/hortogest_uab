/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Ems.Contracts;
using HortoGest.Platform.Security;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Ems.Services;

/// <summary>
/// UC-EMS-06 — modelos das despesas recorrentes (ems.RECURRING_EXPENSE, EMS-RF-006). Os rascunhos são criados pelo
/// <see cref="ExpenseService"/> (ADR-EMS-02); este serviço só avança a próxima data.
/// </summary>
[UseCase("UC-EMS-06")]
[Owns(typeof(RecurringExpense))]
public sealed class RecurringExpenseService(HortoGestDbContext db, ExpenseService expenses)
    : OwnerService(db)
{
    /// <summary>EMS-RF-006: gera os rascunhos das despesas recorrentes vencidas e avança a próxima data.</summary>
    public async Task<int> GenerateDueAsync(DateOnly today, CancellationToken ct = default)
    {
        var due = await Db
            .RecurringExpense.Where(r =>
                r.RexIsActive
                && r.RexNextDueDate <= today
                && (r.RexEndDate == null || r.RexNextDueDate <= r.RexEndDate)
            )
            .ToListAsync(ct);
        var n = 0;
        foreach (var r in due)
        {
            while (
                r.RexNextDueDate <= today
                && (r.RexEndDate is null || r.RexNextDueDate <= r.RexEndDate)
            )
            {
                // primeiro a despesa (gravada pelo ExpenseService), depois a data do modelo (gravada aqui), na mesma transação (ADR-055)
                await InTransactionAsync(
                    async () =>
                    {
                        await expenses.CreateDraftAsync(
                            new ExpenseInput(
                                r.RexExcId,
                                r.RexNextDueDate,
                                r.RexDescription ?? r.RexName,
                                r.RexAmount,
                                0,
                                r.RexCctId,
                                r.RexVslId,
                                SupplierId: r.RexCsuId,
                                Currency: r.RexCurCode
                            ),
                            "RECURRING",
                            r.RexId,
                            ct: ct
                        );
                        r.RexNextDueDate = r.RexFrequency switch
                        {
                            "QUARTERLY" => r.RexNextDueDate.AddMonths(3),
                            "YEARLY" => r.RexNextDueDate.AddYears(1),
                            _ => r.RexNextDueDate.AddMonths(1),
                        };
                        await SaveAsync(ct);
                    },
                    ct
                );
                n++;
            }
        }
        if (n > 0)
        {
            await Notifications.NotifyRolesAsync(
                Db,
                [Roles.Finance],
                "EXPENSE_RECURRING",
                "INFO",
                $"{n} despesa(s) recorrente(s) gerada(s)",
                "Rascunhos criados a partir das despesas recorrentes: junte a fatura e submeta.",
                ct: ct
            );
            await SaveAsync(ct);
        }
        return n;
    }
}
