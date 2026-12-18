/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Tenancy;
using HortoGest.Infrastructure.Tenancy.Catalog;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HortoGest.Platform.Tenancy;

/// <summary>Executa trabalho em nome de uma empresa (scope DI com a empresa definida) ou de todas as empresas ativas.</summary>
public sealed class TenantRunner(
    IServiceScopeFactory scopes,
    TenantStore store,
    ILogger<TenantRunner> log
)
{
    public AsyncServiceScope Scope(TenantInfo tenant)
    {
        var s = scopes.CreateAsyncScope();
        s.ServiceProvider.GetRequiredService<ITenantContext>().Set(tenant, "JOB");
        return s;
    }

    public async Task<AsyncServiceScope> ScopeAsync(string code, CancellationToken ct = default) =>
        Scope(
            await store.FindAsync(code, ct)
                ?? throw new InvalidOperationException($"Empresa {code} inexistente.")
        );

    /// <summary>Corre <paramref name="work"/> em cada empresa ativa; a falha de uma empresa não impede as outras.</summary>
    public async Task<IReadOnlyDictionary<string, T?>> ForEachAsync<T>(
        Func<IServiceProvider, TenantInfo, CancellationToken, Task<T>> work,
        CancellationToken ct = default
    )
    {
        var results = new Dictionary<string, T?>();
        foreach (var t in await store.ListAsync(true, ct))
        {
            await using var s = Scope(t);
            try
            {
                results[t.Code] = await work(s.ServiceProvider, t, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Tarefa falhou na empresa {Tenant}", t.Code);
                results[t.Code] = default;
            }
        }
        return results;
    }
}
