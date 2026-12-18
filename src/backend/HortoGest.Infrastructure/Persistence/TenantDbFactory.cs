/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace HortoGest.Infrastructure.Persistence;

/// <summary>
/// Cria contextos de uma base de empresa fora do pedido (aprovisionamento, tarefas, chaves de assinatura) com os mesmos
/// interceptores do contexto do pedido: carimbos, regras de negócio e auditoria.
/// </summary>
public sealed class TenantDbFactory(IServiceProvider services)
{
    /// <param name="rules">Correr as regras de negócio (falso em cargas de dados já consistentes).</param>
    /// <param name="audit">Registar a auditoria (falso em cargas iniciais).</param>
    public HortoGestDbContext Create(DatabaseTarget target, bool rules = true, bool audit = true)
    {
        var b = new DbContextOptionsBuilder<HortoGestDbContext>().UseTarget(target);
        var interceptors = new List<IInterceptor>();
        if (rules)
            interceptors.Add(
                new BusinessRulesInterceptor(
                    services.GetServices<IEntityRule>(),
                    services.GetService<TimeProvider>()
                )
            );
        if (audit)
            interceptors.Add(
                new AuditInterceptor(
                    services.GetService<IRequestContext>() ?? new SystemRequestContext()
                )
            );
        b.AddInterceptors(interceptors);
        return new HortoGestDbContext(b.Options);
    }
}
