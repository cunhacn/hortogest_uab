/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;

namespace HortoGest.Infrastructure.Ownership;

/// <summary>
/// Base dos serviços donos (um por classe da matriz CRUD/AD): as gravações passam por <see cref="SaveAsync"/>, que as faz
/// dentro do âmbito do serviço para que o <see cref="OwnershipInterceptor"/> confirme a propriedade.
/// </summary>
public abstract class OwnerService(HortoGestDbContext db)
{
    protected HortoGestDbContext Db { get; } = db;

    /// <summary>Grava as alterações pendentes em nome deste serviço.</summary>
    protected async Task SaveAsync(CancellationToken ct = default)
    {
        using (OwnerScope.Enter(GetType()))
            await Db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Confirma as alterações preparadas pelo chamador (endpoints de manutenção simples de uma classe): só passam se
    /// forem todas deste serviço.
    /// </summary>
    public Task CommitAsync(CancellationToken ct = default) => SaveAsync(ct);

    /// <summary>
    /// Coordenação de vários donos numa só transação (ADR-055): cada serviço grava só as suas classes, mas o conjunto é
    /// atómico — se um passo falhar, nada do que os anteriores gravaram fica. Dentro de uma transação já aberta, junta-se a ela.
    /// </summary>
    protected async Task<T> InTransactionAsync<T>(
        Func<Task<T>> work,
        CancellationToken ct = default
    )
    {
        if (Db.Database.CurrentTransaction is not null)
            return await work();
        await using var tx = await Db.Database.BeginTransactionAsync(ct);
        var result = await work();
        await tx.CommitAsync(ct);
        return result;
    }

    /// <summary>Idem, sem resultado.</summary>
    protected Task InTransactionAsync(Func<Task> work, CancellationToken ct = default) =>
        InTransactionAsync(
            async () =>
            {
                await work();
                return true;
            },
            ct
        );

    /// <summary>Executa um bloco (ex.: a sincronização genérica) em nome deste serviço.</summary>
    public async Task<T> AsOwnerAsync<T>(Func<Task<T>> work)
    {
        using (OwnerScope.Enter(GetType()))
            return await work();
    }
}
