/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Emd.Endpoints;
using HortoGest.Modules.Emd.Jobs;
using HortoGest.Modules.Emd.Services;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace HortoGest.Modules.Emd;

/// <summary>Módulo EMD — Executive Management Dashboard (ADR-EMD-05): um serviço por classe e consultas só de leitura.</summary>
public static class EmdModule
{
    public static IServiceCollection AddEmd(this IServiceCollection services)
    {
        services.AddOwnedServices(typeof(EmdModule).Assembly);
        services.AddScoped<EmdQueries>();
        services.AddScoped<KpiDefinitionService>();
        services.AddScoped<KpiTargetService>();
        services.AddScoped<DashboardService>();
        services.AddScoped<KpiSnapshotService>();
        services.AddScoped<KpiAlertService>();
        services.AddScoped<EmdJobs>();
        return services;
    }

    public static void MapEmd(this IEndpointRouteBuilder app) => app.MapEmdEndpoints();
}
