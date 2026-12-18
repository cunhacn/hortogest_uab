/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace HortoGest.Infrastructure.Tenancy.Catalog;

/// <summary>Base de catálogo MySQL (ConnectionStrings:Catalog; HortoGest:Catalog:Database se a ligação for só ao servidor).</summary>
public static class CatalogDatabase
{
    public static DatabaseTarget From(IConfiguration config)
    {
        var cs = config.GetConnectionString("Catalog")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:Catalog em falta (base de catálogo multi-empresa)"
            );
        var name = config["HortoGest:Catalog:Database"] ?? DatabaseProviders.DatabaseOf(cs);
        if (config["HortoGest:Catalog:Database"] is { Length: > 0 })
            cs = DatabaseProviders.ForDatabase(cs, name);
        return new DatabaseTarget(
            cs,
            name,
            config["HortoGest:Catalog:ServerVersion"] ?? config["HortoGest:Database:ServerVersion"]
        );
    }
}
