/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace HortoGest.Infrastructure.Ownership;

/// <summary>
/// Verifica, em cada gravação feita dentro de um <see cref="OwnerScope"/>, que todas as entidades criadas, alteradas ou
/// eliminadas pertencem ao serviço em execução (ADR-052, regra #3). Corre depois das regras de negócio: uma regra que
/// escreva noutra classe também é detetada. Fora de um âmbito (cargas de dados, testes) não há verificação.
/// </summary>
public sealed class OwnershipInterceptor(OwnershipRegistry registry) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result
    )
    {
        Check(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        Check(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void Check(DbContext? db)
    {
        if (db is null || OwnerScope.Current is not { } service)
            return;
        db.ChangeTracker.DetectChanges();
        var wrong = db
            .ChangeTracker.Entries()
            .Where(e =>
                e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                && registry.IsRestricted(e.Entity.GetType())
                && !registry.MayWrite(service, e.Entity)
            )
            .Select(e => $"{e.Entity.GetType().Name} ({e.State})")
            .Distinct()
            .ToList();
        if (wrong.Count > 0)
            throw new OwnershipViolationException(
                $"{service.Name} não é dono de: {string.Join(", ", wrong)} (ADR-052)."
            );
    }
}
