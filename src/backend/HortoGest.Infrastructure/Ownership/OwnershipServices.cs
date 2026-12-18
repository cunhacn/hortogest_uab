/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Reflection;
using HortoGest.Infrastructure.Data.Entities.Fss;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HortoGest.Infrastructure.Ownership;

/// <summary>Registo dos assemblies com serviços donos e do mapa de propriedade (um por aplicação).</summary>
public static class OwnershipServices
{
    private sealed record OwnedAssembly(Assembly Assembly);

    /// <summary>Acrescenta os serviços donos de um assembly (cada módulo chama com o seu).</summary>
    public static IServiceCollection AddOwnedServices(
        this IServiceCollection services,
        Assembly assembly
    )
    {
        services.AddSingleton(new OwnedAssembly(assembly));
        services.TryAddSingleton(sp =>
            Build(sp.GetServices<OwnedAssembly>().Select(a => a.Assembly))
        );
        services.TryAddSingleton<OwnershipInterceptor>();
        return services;
    }

    /// <summary>Mapa com os discriminadores das tabelas com subtipos e os donos do Infrastructure e dos assemblies dados.</summary>
    public static OwnershipRegistry Build(IEnumerable<Assembly> assemblies) =>
        new OwnershipRegistry()
            .Discriminate<SalesDocument>(d => d.SdcDocType == "ND" ? "NC" : d.SdcDocType)
            .Scan(assemblies.Append(typeof(OwnershipRegistry).Assembly).Distinct().ToArray());
}
