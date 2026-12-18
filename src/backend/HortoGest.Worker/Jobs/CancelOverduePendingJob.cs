/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Modules.Fps.Jobs;
using HortoGest.Platform.Tenancy;
using Quartz;

namespace HortoGest.Worker.Jobs;

[DisallowConcurrentExecution]
public sealed class CancelOverduePendingJob(
    TenantRunner tenants,
    ILogger<CancelOverduePendingJob> log
) : IJob
{
    public async Task Execute(IJobExecutionContext ctx)
    {
        var r = await tenants.ForEachAsync(
            (sp, _, ct) => sp.GetRequiredService<FpsJobs>().CancelOverduePendingAsync(ct),
            ctx.CancellationToken
        );
        foreach (var (t, n) in r)
            if (n > 0)
                log.LogInformation(
                    "FPL-005 [{Tenant}]: {N} pesca(s) pendente(s) cancelada(s)",
                    t,
                    n
                );
    }
}
