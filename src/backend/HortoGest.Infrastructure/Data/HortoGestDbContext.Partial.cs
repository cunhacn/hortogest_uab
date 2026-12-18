/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Identity;
using HortoGest.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Infrastructure.Data;

/// <summary>
/// Afinações ao modelo gerado por scaffolding (database-first). O ficheiro HortoGestDbContext.cs é regenerado; tudo o que
/// for manual fica aqui. O <see cref="PhysicalModel"/> ajusta nomes, tipos, chaves e valores por omissão ao esquema MySQL.
/// </summary>
public partial class HortoGestDbContext
{
    /// <summary>Origem e motivo das alterações em curso (USER, SYNC, RULE), lidos pelas regras de negócio e pelos históricos.</summary>
    public Rules.ChangeContext Changes { get; } = new();

    /// <summary>Desliga as regras de negócio (só para cargas de dados de referência já validados).</summary>
    public bool SkipRules { get; set; }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        ConfigureDerivedViews(modelBuilder);
        // tabelas do Identity e histórico de migrações vêm do scaffolding mas vivem no catálogo (AppIdentityDbContext)
        PhysicalModel.Apply(
            modelBuilder,
            "plt.key_sequence:KSQ",
            typeof(AspNetRoleClaims),
            typeof(AspNetRoles),
            typeof(AspNetUserClaims),
            typeof(AspNetUserLogins),
            typeof(AspNetUserTokens),
            typeof(AspNetUsers),
            typeof(EfMigrationsHistory)
        );
    }
}
