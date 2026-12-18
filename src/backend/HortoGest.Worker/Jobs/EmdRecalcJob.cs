/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Modules.Emd.Jobs;
using HortoGest.Platform.Tenancy;
using Quartz;

namespace HortoGest.Worker.Jobs;

/// <summary>UC-EMD-08: recálculo dos indicadores, em cada empresa.</summary>
[DisallowConcurrentExecution]
public sealed class EmdRecalcJob(TenantRunner tenants, ILogger<EmdRecalcJob> log) : IJob
{
    public async Task Execute(IJobExecutionContext ctx)
    {
        foreach (
            var (t, r) in await tenants.ForEachAsync(
                (sp, _, ct) => sp.GetRequiredService<EmdJobs>().RecalcAsync(ct),
                ctx.CancellationToken
            )
        )
            log.LogInformation("EMD [{Tenant}]: {Result}", t, r);
    }
}
