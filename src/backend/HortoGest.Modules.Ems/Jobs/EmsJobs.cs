/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure;
using HortoGest.Modules.Ems.Services;

namespace HortoGest.Modules.Ems.Jobs;

/// <summary>Tarefas periódicas do EMS (Worker): despesas recorrentes, sugestões e avisos de vencimento.</summary>
public sealed class EmsJobs(
    ExpenseAutomation auto,
    RecurringExpenseService recurring,
    SystemParameters par
)
{
    public async Task<object> DailyAsync(CancellationToken ct)
    {
        var today = ExpenseService.Today();
        return new
        {
            recurring = await recurring.GenerateDueAsync(today, ct),
            suggested = await auto.SweepAsync(ct),
            dueReminders = await auto.DueRemindersAsync(
                today,
                await par.IntAsync("EMS_DUE_SOON_DAYS", 5, ct),
                ct
            ),
        };
    }
}
