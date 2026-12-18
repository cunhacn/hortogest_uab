/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Modules.Fss.Jobs;
using HortoGest.Platform.Tenancy;
using Quartz;

namespace HortoGest.Worker.Jobs;

[DisallowConcurrentExecution]
public sealed class AgtJob(TenantRunner tenants, ILogger<AgtJob> log) : IJob
{
    public async Task Execute(IJobExecutionContext ctx)
    {
        foreach (
            var (t, r) in await tenants.ForEachAsync(
                (sp, _, ct) => sp.GetRequiredService<FssJobs>().AgtAsync(ct),
                ctx.CancellationToken
            )
        )
            log.LogInformation("AGT [{Tenant}]: {Result}", t, r);
    }
}
