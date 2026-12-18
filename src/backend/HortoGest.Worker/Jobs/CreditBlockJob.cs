/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Modules.Fss.Jobs;
using HortoGest.Platform.Tenancy;
using Quartz;

namespace HortoGest.Worker.Jobs;

[DisallowConcurrentExecution]
public sealed class CreditBlockJob(TenantRunner tenants, ILogger<CreditBlockJob> log) : IJob
{
    public async Task Execute(IJobExecutionContext ctx)
    {
        foreach (
            var (t, n) in await tenants.ForEachAsync(
                (sp, _, ct) => sp.GetRequiredService<FssJobs>().BlockOverdueBuyersAsync(ct),
                ctx.CancellationToken
            )
        )
            if (n > 0)
                log.LogInformation("FSSR-003 [{Tenant}]: {N} comprador(es) bloqueado(s)", t, n);
    }
}
