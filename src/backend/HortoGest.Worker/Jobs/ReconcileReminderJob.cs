/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Modules.Fss.Jobs;
using HortoGest.Platform.Tenancy;
using Quartz;

namespace HortoGest.Worker.Jobs;

[DisallowConcurrentExecution]
public sealed class ReconcileReminderJob(TenantRunner tenants) : IJob
{
    public async Task Execute(IJobExecutionContext ctx)
    {
        await tenants.ForEachAsync(
            async (sp, _, ct) =>
            {
                await sp.GetRequiredService<FssJobs>().ReconcileRemindersAsync(ct);
                return 0;
            },
            ctx.CancellationToken
        );
    }
}
