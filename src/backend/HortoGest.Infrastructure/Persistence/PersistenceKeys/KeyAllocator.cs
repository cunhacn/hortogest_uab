/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Collections.Concurrent;
using System.Data;
using System.Data.Common;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;

namespace HortoGest.Infrastructure.Persistence.Keys;

/// <summary>
/// Tabela de chaves (<c>plt.key_sequence</c> nas bases das empresas, <c>cat.key_sequence</c> no catálogo) — ADR-041.
/// <list type="bullet">
/// <item>Fora de uma transação reserva blocos (por omissão 20 valores) numa transação curta e entrega-os da memória;</item>
/// <item>dentro de uma transação reserva um valor de cada vez na mesma transação: se for anulada, a reserva também é
/// (não fica nenhum bloco em memória que possa repetir valores) e as inserções concorrentes da mesma tabela ficam
/// ordenadas pela ordem de confirmação;</item>
/// <item>a primeira reserva de uma tabela inicializa a sequência com MAX(chave) + 1 (dados carregados por importação).</item>
/// </list>
/// </summary>
public static class KeyAllocator
{
    public const int DefaultBlock = 20;

    /// <summary>Tabelas com reserva de um valor de cada vez (feed de sincronização: ordem de inserção sem lacunas grandes).</summary>
    public static readonly HashSet<string> Unblocked = new(StringComparer.OrdinalIgnoreCase)
    {
        "plt.change_log",
    };

    private sealed class Block
    {
        public long Next;
        public long Limit;
    }

    private static readonly ConcurrentDictionary<string, Block> Blocks = new();
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Locks = new();

    /// <summary>Esquece os blocos em memória (testes que recriam as bases).</summary>
    public static void Reset() => Blocks.Clear();

    public static long Next(DbContext ctx, IEntityType et, string sequence) =>
        NextAsync(ctx, et, sequence, CancellationToken.None, sync: true)
            .AsTask()
            .GetAwaiter()
            .GetResult();

    public static ValueTask<long> NextAsync(
        DbContext ctx,
        IEntityType et,
        string sequence,
        CancellationToken ct
    ) => NextAsync(ctx, et, sequence, ct, sync: false);

    private static async ValueTask<long> NextAsync(
        DbContext ctx,
        IEntityType et,
        string sequence,
        CancellationToken ct,
        bool sync
    )
    {
        var keyTable =
            ctx.Model.FindAnnotation(KeyTableAnnotation)?.Value as string ?? "plt.key_sequence:KSQ";

        var inTx = ctx.Database.CurrentTransaction is not null;
        if (inTx)
            return await ReserveAsync(ctx, keyTable, et, sequence, 1, sync, ct);

        var scope = Scope(ctx) + "|" + sequence;
        var gate = Locks.GetOrAdd(scope, _ => new SemaphoreSlim(1, 1));
        if (sync)
            gate.Wait(ct);
        else
            await gate.WaitAsync(ct);
        try
        {
            var b = Blocks.GetOrAdd(scope, _ => new Block());
            if (b.Next >= b.Limit)
            {
                var size = Unblocked.Contains(sequence) ? 1 : DefaultBlock;
                var first = await ReserveAsync(ctx, keyTable, et, sequence, size, sync, ct);
                b.Next = first;
                b.Limit = first + size;
            }
            return b.Next++;
        }
        finally
        {
            gate.Release();
        }
    }

    public const string KeyTableAnnotation = "HortoGest:KeyTable";

    /// <summary>"plt.key_sequence:KSQ" → (plt, key_sequence, ksq).</summary>
    public static (string? Schema, string Table, string Prefix) ParseKeyTable(string keyTable)
    {
        var (t, prefix) = keyTable.Split(':') is [var a, var b] ? (a, b) : (keyTable, "KSQ");
        var parts = t.Split('.');
        return (parts.Length > 1 ? parts[0] : null, parts[^1], prefix.ToLowerInvariant());
    }

    private static string Scope(DbContext ctx)
    {
        try
        {
            return ctx.Database.GetConnectionString() ?? ctx.GetType().Name;
        }
        catch (InvalidOperationException)
        {
            return ctx.GetType().Name;
        }
    }

    /// <summary>Reserva <paramref name="size"/> valores e devolve o primeiro.</summary>
    private static async ValueTask<long> ReserveAsync(
        DbContext ctx,
        string keyTable,
        IEntityType et,
        string sequence,
        int size,
        bool sync,
        CancellationToken ct
    )
    {
        var (schema, tableName, prefix) = ParseKeyTable(keyTable);
        var kt = PhysicalNaming.Table(schema, tableName);
        var name = PhysicalNaming.Column(prefix + "_name");
        var next = PhysicalNaming.Column(prefix + "_next_value");

        var db = ctx.Database;
        var opened = db.GetDbConnection().State != ConnectionState.Open;
        if (opened)
        {
            if (sync)
                db.OpenConnection();
            else
                await db.OpenConnectionAsync(ct);
        }
        try
        {
            var conn = db.GetDbConnection();
            var ambient = db.CurrentTransaction?.GetDbTransaction();
            for (var attempt = 0; ; attempt++)
            {
                var own = ambient is null
                    ? (sync ? conn.BeginTransaction() : await conn.BeginTransactionAsync(ct))
                    : null;
                var tx = ambient ?? own!;
                try
                {
                    int updated;
                    await using (
                        var up = Command(
                            conn,
                            tx,
                            $"UPDATE {kt} SET {next} = {next} + {size.ToString(CultureInfo.InvariantCulture)} WHERE {name} = @n"
                        )
                    )
                    {
                        Parameter(up, "n", sequence);
                        updated = sync ? up.ExecuteNonQuery() : await up.ExecuteNonQueryAsync(ct);
                    }
                    long first;
                    if (updated == 0)
                    {
                        // primeira reserva desta tabela: continua a partir da maior chave existente
                        var start = await MaxKeyAsync(conn, tx, et, sync, ct) + 1;
                        await using var ins = Command(
                            conn,
                            tx,
                            $"INSERT INTO {kt} ({name}, {next}) VALUES (@n, @v)"
                        );
                        Parameter(ins, "n", sequence);
                        Parameter(ins, "v", start + size);
                        if (sync)
                            ins.ExecuteNonQuery();
                        else
                            await ins.ExecuteNonQueryAsync(ct);
                        first = start;
                    }
                    else
                    {
                        await using var sel = Command(
                            conn,
                            tx,
                            $"SELECT {next} FROM {kt} WHERE {name} = @n"
                        );
                        Parameter(sel, "n", sequence);
                        var v = sync ? sel.ExecuteScalar() : await sel.ExecuteScalarAsync(ct);
                        first = System.Convert.ToInt64(v, CultureInfo.InvariantCulture) - size;
                    }
                    if (own is not null)
                    {
                        if (sync)
                            own.Commit();
                        else
                            await own.CommitAsync(ct);
                    }
                    return first;
                }
                catch (DbException) when (own is not null && attempt < 3)
                {
                    // duas inicializações em simultâneo: a segunda falha na chave única e repete
                    if (sync)
                        own.Rollback();
                    else
                        await own.RollbackAsync(ct);
                }
                finally
                {
                    if (own is not null)
                    {
                        if (sync)
                            own.Dispose();
                        else
                            await own.DisposeAsync();
                    }
                }
            }
        }
        finally
        {
            if (opened)
            {
                if (sync)
                    db.CloseConnection();
                else
                    await db.CloseConnectionAsync();
            }
        }
    }

    private static void Parameter(DbCommand cmd, string name, object value)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.Value = value;
        cmd.Parameters.Add(p);
    }

    private static DbCommand Command(DbConnection conn, DbTransaction tx, string sql)
    {
        var c = conn.CreateCommand();
        c.CommandText = sql;
        c.Transaction = tx;
        return c;
    }

    private static async ValueTask<long> MaxKeyAsync(
        DbConnection conn,
        DbTransaction tx,
        IEntityType et,
        bool sync,
        CancellationToken ct
    )
    {
        var table = et.GetTableName();
        var pk = et.FindPrimaryKey()?.Properties[0];
        if (table is null || pk is null)
            return 0;
        var schema = et.GetSchema();
        var col = pk.GetColumnName(StoreObjectIdentifier.Table(table, schema))
            ?? pk.GetColumnName();
        await using var cmd = Command(conn, tx, $"SELECT MAX({col}) FROM {table}");
        var v = sync ? cmd.ExecuteScalar() : await cmd.ExecuteScalarAsync(ct);
        return v is null or DBNull ? 0 : System.Convert.ToInt64(v, CultureInfo.InvariantCulture);
    }
}
