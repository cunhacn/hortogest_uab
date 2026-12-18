/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Data.Common;
using System.Text.Json;
using HortoGest.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace HortoGest.Infrastructure.Persistence.Setup;

/// <summary>
/// Criação de bases MySQL e aplicação do esquema gerado (db/out/mysql/hortogest_{schema,catalog}.json): cria a base
/// (utf8mb4) e executa as instruções pela ordem. Usado pelo aprovisionamento de empresas, pelo HortoGest.DbTool e pelos testes.
/// </summary>
public static class SchemaInstaller
{
    /// <summary>Pasta db/ do repositório (ou HortoGest:Database:Scripts / HortoGest:Tenancy:Scripts).</summary>
    public static string ScriptsRoot(string? configured = null)
    {
        if (configured is { Length: > 0 }) return configured;
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var cand = Path.Combine(dir.FullName, "db");
            if (File.Exists(Path.Combine(cand, "out", "mysql", "hortogest_schema.json"))) return cand;
        }
        throw new InvalidOperationException("Scripts da base de dados não encontrados (db/out/mysql; HortoGest:Database:Scripts).");
    }

    // ------------------------------------------------------------------ criar / remover bases
    /// <summary>Cria a base vazia da empresa ou do catálogo (<paramref name="server"/>: ligação ao servidor). Falha se já existir.</summary>
    public static async Task CreateDatabaseAsync(string server, string database, CancellationToken ct = default)
    {
        Validate(database);
        if (await ScalarAsync(server, $"SELECT 1 FROM information_schema.schemata WHERE schema_name = '{database}'", ct) is not null)
            throw new InvalidOperationException($"A base de dados {database} já existe.");
        await ExecAsync(server, [$"CREATE DATABASE `{database}` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci"], ct);
    }

    /// <summary>Remove a base (testes e ferramentas de desenvolvimento).</summary>
    public static async Task DropDatabaseAsync(string server, string database, CancellationToken ct = default)
    {
        Validate(database);
        await ExecAsync(server, [$"DROP DATABASE IF EXISTS `{database}`"], ct);
        Keys.KeyAllocator.Reset();
    }

    public static async Task<bool> ExistsAsync(string server, string database, CancellationToken ct = default) =>
        await ScalarAsync(server, $"SELECT 1 FROM information_schema.schemata WHERE schema_name = '{database.Replace("'", "")}'", ct) is not null;

    private static void Validate(string database)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(database, "^[A-Za-z_][A-Za-z0-9_]{0,62}$"))
            throw new ArgumentException($"Nome de base de dados inválido: {database}.");
    }

    // ------------------------------------------------------------------ esquema
    /// <summary>Aplica o esquema gerado (kind = "schema" para a base de uma empresa, "catalog" para o catálogo).</summary>
    public static async Task ApplyAsync(DatabaseTarget target, string kind, string? scriptsRoot = null, CancellationToken ct = default)
    {
        var path = Path.Combine(ScriptsRoot(scriptsRoot), "out", "mysql", $"hortogest_{kind}.json");
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(path, ct));
        var statements = doc.RootElement.GetProperty("statements").EnumerateArray().Select(e => e.GetString()!).ToList();
        await ExecAsync(target.ConnectionString, statements, ct);
    }

    /// <summary>Tabelas do ASP.NET Core Identity no catálogo, criadas pelo EF Core a partir do modelo.</summary>
    public static async Task CreateIdentityTablesAsync(DatabaseTarget catalog, CancellationToken ct = default)
    {
        await using var db = new AppIdentityDbContext(new DbContextOptionsBuilder<AppIdentityDbContext>().UseTarget(catalog, AppIdentityDbContext.HistoryTable).Options);
        await db.GetService<IRelationalDatabaseCreator>().CreateTablesAsync(ct);
    }

    // ------------------------------------------------------------------ execução
    private static async Task<object?> ScalarAsync(string cs, string sql, CancellationToken ct)
    {
        await using var conn = DatabaseProviders.CreateConnection(cs);
        await conn.OpenAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        var v = await cmd.ExecuteScalarAsync(ct);
        return v is DBNull ? null : v;
    }

    /// <summary>Executa as instruções pela ordem (o DDL do MySQL não é transacional; <paramref name="transactional"/> serve às migrações de dados).</summary>
    public static async Task ExecAsync(string cs, IReadOnlyList<string> statements, CancellationToken ct, bool transactional = false)
    {
        await using var conn = DatabaseProviders.CreateConnection(cs);
        await conn.OpenAsync(ct);
        DbTransaction? tx = transactional ? await conn.BeginTransactionAsync(ct) : null;
        foreach (var s in statements)
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = s;
            cmd.CommandTimeout = 600;
            cmd.Transaction = tx;
            try { await cmd.ExecuteNonQueryAsync(ct); }
            catch (DbException ex) { throw new InvalidOperationException($"MySQL: {ex.Message}\n{(s.Length > 400 ? s[..400] + "…" : s)}", ex); }
        }
        if (tx is not null) await tx.CommitAsync(ct);
    }
}
