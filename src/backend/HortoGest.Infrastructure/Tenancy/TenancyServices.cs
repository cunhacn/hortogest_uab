/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Identity;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Infrastructure.Persistence;
using HortoGest.Infrastructure.Tenancy.Catalog;
using HortoGest.Infrastructure.Tenancy.Provisioning;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HortoGest.Infrastructure.Tenancy;

public static class TenancyServices
{
    /// <summary>
    /// Serviços do catálogo multi-empresa partilhados pela API de negócio, pelo Worker e pela Gestão de Empresas:
    /// CatalogDbContext, Identity (utilizadores globais), resolução de connection strings, cache de empresas,
    /// associações e aprovisionamento.
    /// </summary>
    public static IServiceCollection AddTenantCatalog(
        this IServiceCollection services,
        IConfiguration config
    )
    {
        var catalog = CatalogDatabase.From(config);
        services.AddSingleton(catalog);
        services.AddSingleton(TimeProvider.System);
        services.AddOwnedServices(typeof(TenancyServices).Assembly);
        services.AddDbContextFactory<CatalogDbContext>(
            (sp, o) =>
                o.UseTarget(catalog).AddInterceptors(sp.GetRequiredService<OwnershipInterceptor>())
        );
        services.AddDbContext<AppIdentityDbContext>(o =>
            o.UseTarget(catalog, AppIdentityDbContext.HistoryTable)
        );
        services.AddSingleton<TenantConnections>();
        services.AddSingleton<TenantStore>();
        services.AddScoped<MembershipService>();
        services.AddScoped<TenantProvisioner>();
        services.AddScoped<TenantBrandingService>();
        services.AddScoped<TenantSuspensionService>();
        services.AddScoped<TenantMigrationService>();
        return services;
    }
}
