/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Modules.Fps.Jobs;
using HortoGest.Platform.Tenancy;
using Quartz;

namespace HortoGest.Worker.Jobs;

[DisallowConcurrentExecution]
public sealed class WeatherJob(TenantRunner tenants, ILogger<WeatherJob> log) : IJob
{
    public async Task Execute(IJobExecutionContext ctx)
    {
        await tenants.ForEachAsync(
            async (sp, t, ct) =>
            {
                try
                {
                    log.LogInformation(
                        "Previsões atualizadas [{Tenant}]: {Result}",
                        t.Code,
                        await sp.GetRequiredService<FpsJobs>().WeatherAsync(ct)
                    );
                }
                catch (HttpRequestException ex)
                {
                    log.LogWarning(ex, "Open-Meteo indisponível; mantêm-se as últimas previsões");
                }
                return 0;
            },
            ctx.CancellationToken
        );
    }
}
