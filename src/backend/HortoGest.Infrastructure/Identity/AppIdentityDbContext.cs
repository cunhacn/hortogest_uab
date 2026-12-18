/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Infrastructure.Identity;

/// <summary>Tabelas do Identity na base de catálogo (AspNetUsers, …), criadas pelo EF Core no aprovisionamento do catálogo.</summary>
public sealed class AppIdentityDbContext(DbContextOptions<AppIdentityDbContext> options)
    : IdentityDbContext<AppIdentityUser, IdentityRole<Guid>, Guid>(options)
{
    /// <summary>Tabela do histórico de migrações do EF Core (não usada: as tabelas são criadas a partir do modelo).</summary>
    public const string HistoryTable = "identity___ef_migrations_history";

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema("identity");
        // nomes físicos e chaves; as tabelas ficam no catálogo, com a tabela de chaves cat.catalog_key_sequence
        HortoGest.Infrastructure.Persistence.PhysicalModel.Apply(
            builder,
            "cat.catalog_key_sequence:CKS",
            physicalNames: false
        );
    }
}
