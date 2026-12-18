/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Modules.Ems.Jobs;
using HortoGest.Platform.Tenancy;
using Quartz;

namespace HortoGest.Worker.Jobs;

[DisallowConcurrentExecution]
public sealed class EmsDailyJob(TenantRunner tenants, ILogger<EmsDailyJob> log) : IJob
{
    public async Task Execute(IJobExecutionContext ctx)
    {
        foreach (
            var (t, r) in await tenants.ForEachAsync(
                (sp, _, ct) => sp.GetRequiredService<EmsJobs>().DailyAsync(ct),
                ctx.CancellationToken
            )
        )
            log.LogInformation("EMS diário [{Tenant}]: {Result}", t, r);
    }
}
