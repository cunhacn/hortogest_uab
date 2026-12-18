/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Persistence;
using HortoGest.Infrastructure.Tenancy.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace HortoGest.Infrastructure.Tenancy;

/// <summary>
/// Constrói a base de dados MySQL de cada empresa a partir do modelo de ligação ao servidor (credenciais só na configuração
/// ou no cofre): <c>ConnectionStrings:TenantTemplate</c>; uma empresa noutro servidor indica a sua cadeia em TNT_CONNECTION_REF
/// (nome de outra entrada de ConnectionStrings). <c>ConnectionStrings:TenantAdmin</c>, se existir, é a ligação usada para
/// criar e remover bases.
/// </summary>
public sealed class TenantConnections(IConfiguration config)
{
    public string Template(string? connectionRef = null)
    {
        if (connectionRef is { Length: > 0 } r)
            return config.GetConnectionString(r)
                ?? throw new InvalidOperationException($"ConnectionStrings:{r} em falta");
        return config.GetConnectionString("TenantTemplate")
            ?? config.GetConnectionString("Catalog")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:TenantTemplate em falta (modelo de ligação ao servidor MySQL das empresas)."
            );
    }

    public DatabaseTarget For(TenantInfo t) => For(t.DbName, t.ConnectionRef, t.DbServerVersion);

    public DatabaseTarget For(
        string dbName,
        string? connectionRef = null,
        string? serverVersion = null
    ) =>
        new(
            DatabaseProviders.ForDatabase(Template(connectionRef), dbName),
            dbName,
            serverVersion ?? config["HortoGest:Database:ServerVersion"]
        );

    /// <summary>Ligação de administração ao servidor (sem base), para criar e remover bases.</summary>
    public string Server(string? connectionRef = null) =>
        DatabaseProviders.Server(
            config.GetConnectionString("TenantAdmin") ?? Template(connectionRef)
        );
}
