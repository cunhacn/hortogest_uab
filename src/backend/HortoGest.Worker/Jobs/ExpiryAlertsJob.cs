/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Modules.Fps.Jobs;
using HortoGest.Platform.Tenancy;
using Quartz;

namespace HortoGest.Worker.Jobs;

[DisallowConcurrentExecution]
public sealed class ExpiryAlertsJob(TenantRunner tenants, ILogger<ExpiryAlertsJob> log) : IJob
{
    public async Task Execute(IJobExecutionContext ctx)
    {
        foreach (
            var (t, n) in await tenants.ForEachAsync(
                (sp, _, ct) => sp.GetRequiredService<FpsJobs>().ExpiryAlertsAsync(ct),
                ctx.CancellationToken
            )
        )
            log.LogInformation("Alertas de validade enviados [{Tenant}]: {N}", t, n);
    }
}
