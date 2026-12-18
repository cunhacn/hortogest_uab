/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace HortoGest.Infrastructure.Persistence;

/// <summary>Configuração do provider MySQL do EF Core (Microting.EntityFrameworkCore.MySql) e das cadeias de ligação.</summary>
public static class DatabaseProviders
{
    /// <summary>Versão de referência do servidor (MySQL 8.4 LTS); a mínima suportada é a 8.0.16 (restrições CHECK).</summary>
    public const string DefaultServerVersion = "8.4.0";
    public const string MinimumServerVersion = "8.0.16";

    public static DbContextOptionsBuilder<T> UseTarget<T>(
        this DbContextOptionsBuilder<T> b,
        DatabaseTarget t,
        string? migrationsHistoryTable = null
    )
        where T : DbContext
    {
        ((DbContextOptionsBuilder)b).UseTarget(t, migrationsHistoryTable);
        return b;
    }

    /// <summary>Configura o DbContext para a base indicada (todos os DbContext do HortoGest usam este método).</summary>
    public static DbContextOptionsBuilder UseTarget(
        this DbContextOptionsBuilder b,
        DatabaseTarget t,
        string? migrationsHistoryTable = null
    )
    {
        b.UseMySql(
            t.ConnectionString,
            new MySqlServerVersion(Version.Parse(t.ServerVersion ?? DefaultServerVersion)),
            o =>
            {
                o.CommandTimeout(60);
                if (migrationsHistoryTable is not null)
                    o.MigrationsHistoryTable(migrationsHistoryTable);
            }
        );
        // carimbos de linha (created_at, updated_at, row_version) em todos os contextos
        b.AddInterceptors(RowStamping.Instance);
        return b;
    }

    /// <summary>Cadeia de ligação da base <paramref name="database"/> a partir de um modelo (servidor + credenciais).</summary>
    public static string ForDatabase(string template, string database) =>
        new MySqlConnectionStringBuilder(template) { Database = database }.ConnectionString;

    /// <summary>Cadeia de ligação ao servidor sem base (para CREATE/DROP DATABASE).</summary>
    public static string Server(string template) =>
        new MySqlConnectionStringBuilder(template) { Database = "" }.ConnectionString;

    /// <summary>Nome da base indicado na cadeia de ligação.</summary>
    public static string DatabaseOf(string cs) => new MySqlConnectionStringBuilder(cs).Database;

    public static DbConnection CreateConnection(string connectionString) =>
        new MySqlConnection(connectionString);

    public static DbConnection CreateConnection(DatabaseTarget t) =>
        CreateConnection(t.ConnectionString);
}
