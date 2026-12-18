/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Tenancy.Catalog;
using HortoGest.Platform;
using Quartz;

namespace HortoGest.Worker.Jobs;

/// <summary>As tarefas não se sobrepõem a si próprias (DisallowConcurrentExecution); cada execução percorre as empresas ativas do catálogo,
/// cada uma num scope DI próprio ligado à sua base (TenantRunner) — a falha numa empresa não afeta as outras.</summary>
[DisallowConcurrentExecution]
public sealed class OutboxJob(
    OutboxDispatcher dispatcher,
    TenantStore store,
    ILogger<OutboxJob> log
) : IJob
{
    public async Task Execute(IJobExecutionContext ctx)
    {
        foreach (var t in await store.ListAsync(true, ctx.CancellationToken)) // um outbox por empresa (ADR-023)
        {
            try
            {
                while (await dispatcher.DispatchAsync(t, 100, ctx.CancellationToken) == 100) { }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Outbox da empresa {Tenant} falhou", t.Code);
            }
        }
    }
}
