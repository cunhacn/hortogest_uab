/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Persistence;
using HortoGest.Infrastructure.Tenancy.Catalog;

namespace HortoGest.Infrastructure.Tenancy;

/// <summary>Empresa do pedido/tarefa corrente (scoped). Determina a base de dados do <see cref="Data.HortoGestDbContext"/>.</summary>
public interface ITenantContext
{
    TenantInfo? Tenant { get; }
    bool HasTenant { get; }

    /// <summary>Origem: SUBDOMAIN, HEADER, SESSION, DEFAULT, JOB.</summary>
    string? Source { get; }
    void Set(TenantInfo tenant, string source);

    /// <summary>Troca explícita de empresa (POST /auth/switch), depois de validada a associação.</summary>
    void Switch(TenantInfo tenant);

    /// <summary>Base de dados MySQL da empresa.</summary>
    DatabaseTarget Database { get; }
    string ConnectionString => Database.ConnectionString;
}
