/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using HortoGest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Platform.Data;

/// <summary>
/// Leitura e escrita genérica de linhas em JSON (chaves = nomes de colunas em minúsculas) sobre as entidades do EF Core,
/// com as regras de negócio da gravação (ADR-041) — usada pela sincronização dos dispositivos. Todas as tabelas e colunas são validadas contra o
/// <see cref="TableCatalog"/>; os valores JSON são convertidos para os tipos das propriedades.
/// </summary>
public sealed class GenericRows(HortoGestDbContext db)
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static readonly MethodInfo SetMethod = typeof(DbContext)
        .GetMethods()
        .Single(m => m.Name == nameof(DbContext.Set) && m.GetParameters().Length == 0);

    private sealed record Map(
        Type Type,
        PropertyInfo Pk,
        IReadOnlyList<(TableCatalog.Column Column, PropertyInfo Prop)> Columns
    )
    {
        public PropertyInfo? Prop(string column) =>
            Columns
                .FirstOrDefault(c =>
                    c.Column.Name.Equals(column, StringComparison.OrdinalIgnoreCase)
                )
                .Prop;

        public TableCatalog.Column? Col(string column) =>
            Columns
                .FirstOrDefault(c =>
                    c.Column.Name.Equals(column, StringComparison.OrdinalIgnoreCase)
                )
                .Column;
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Map> Maps =
        new();

    private static Map MapOf(TableCatalog.Table t) => Maps.GetOrAdd(t.Name, _ =>
        {
            var type = Rules.EntityTypes.Of(t.Name) ?? throw new TableCatalog.KeyError(t.Name);
            var cols = t
                .Columns.Select(c => (c, type.GetProperty(Rules.EntityTypes.Pascal(c.Name))))
                .Where(x => x.Item2 is not null)
                .Select(x => (x.c, x.Item2!))
                .ToList();
            return new Map(type, type.GetProperty(Rules.EntityTypes.Pascal(t.Pk))!, cols);
        });

    private IQueryable<object> Query(Map m, bool tracking = false)
    {
        var q = (IQueryable<object>)SetMethod.MakeGenericMethod(m.Type).Invoke(db, null)!;
        return tracking ? q : q.AsNoTracking();
    }

    private static IQueryable<object> Where(
        IQueryable<object> q,
        Map m,
        PropertyInfo prop,
        object? value
    )
    {
        var x = Expression.Parameter(typeof(object), "x");
        var body = Expression.Equal(
            Expression.Property(Expression.Convert(x, m.Type), prop),
            Expression.Constant(value, prop.PropertyType)
        );
        return q.Where(Expression.Lambda<Func<object, bool>>(body, x));
    }

    private static IQueryable<object> WhereIn(
        IQueryable<object> q,
        Map m,
        PropertyInfo prop,
        System.Collections.IList values
    )
    {
        var x = Expression.Parameter(typeof(object), "x");
        var contains = typeof(Enumerable)
            .GetMethods()
            .Single(mi => mi.Name == "Contains" && mi.GetParameters().Length == 2)
            .MakeGenericMethod(prop.PropertyType);
        var body = Expression.Call(
            contains,
            Expression.Constant(values),
            Expression.Property(Expression.Convert(x, m.Type), prop)
        );
        return q.Where(Expression.Lambda<Func<object, bool>>(body, x));
    }

    public async Task<List<JsonObject>> ListAsync(
        TableCatalog.Table t,
        string? orderBy = null,
        int limit = 1000,
        CancellationToken ct = default
    )
    {
        var m = MapOf(t);
        var prop = orderBy is not null && m.Prop(orderBy) is { } p ? p : m.Pk;
        var x = Expression.Parameter(typeof(object), "x");
        var key = Expression.Lambda<Func<object, object>>(
            Expression.Convert(
                Expression.Property(Expression.Convert(x, m.Type), prop),
                typeof(object)
            ),
            x
        );
        var rows = await Query(m).OrderBy(key).Take(limit).ToListAsync(ct);
        return rows.Select(r => ToJson(m, r)).ToList();
    }

    public async Task<List<JsonObject>> GetManyAsync(
        TableCatalog.Table t,
        IReadOnlyCollection<string> keys,
        CancellationToken ct = default
    )
    {
        if (keys.Count == 0)
            return [];
        var m = MapOf(t);
        var list = (System.Collections.IList)
            Activator.CreateInstance(typeof(List<>).MakeGenericType(m.Pk.PropertyType))!;
        foreach (var k in keys)
            if (TryKey(m, k, out var v))
                list.Add(v);
        if (list.Count == 0)
            return [];
        var rows = await WhereIn(Query(m), m, m.Pk, list).ToListAsync(ct);
        return rows.Select(r => ToJson(m, r)).ToList();
    }

    public async Task<JsonObject?> GetAsync(
        TableCatalog.Table t,
        string key,
        CancellationToken ct = default
    ) => (await GetManyAsync(t, [key], ct)).FirstOrDefault();

    public async Task<List<JsonObject>> WhereAsync(
        TableCatalog.Table t,
        string column,
        object value,
        CancellationToken ct = default
    )
    {
        var m = MapOf(t);
        var prop = m.Prop(column) ?? throw new ArgumentException(column);
        var v = value is JsonNode n
            ? FromJson(n, prop.PropertyType, m.Col(column)!)
            : Convert(value, prop.PropertyType);
        var rows = await Where(Query(m), m, prop, v).ToListAsync(ct);
        return rows.Select(r => ToJson(m, r)).ToList();
    }

    /// <summary>Insere as colunas presentes no JSON (as restantes ficam com os valores por omissão da entidade). Devolve a linha criada.</summary>
    public async Task<JsonObject> InsertAsync(
        TableCatalog.Table t,
        JsonObject values,
        CancellationToken ct = default
    )
    {
        var m = MapOf(t);
        var entity = Activator.CreateInstance(m.Type)!;
        Apply(m, entity, values);
        db.Add(entity);
        await db.SaveChangesAsync(ct);
        return ToJson(m, entity);
    }

    /// <summary>Altera as colunas presentes no JSON. Se <paramref name="expectedVersion"/> for indicado aplica concorrência otimista (nulo se não coincidir).</summary>
    public async Task<JsonObject?> UpdateAsync(
        TableCatalog.Table t,
        string key,
        JsonObject values,
        int? expectedVersion = null,
        CancellationToken ct = default
    )
    {
        var m = MapOf(t);
        if (!TryKey(m, key, out var k))
            return null;
        var entity = await Where(Query(m, tracking: true), m, m.Pk, k).FirstOrDefaultAsync(ct);
        if (entity is null)
            return null;
        var rv = m.Prop($"{t.Prefix}_ROW_VERSION");
        if (expectedVersion is not null && rv is not null)
        {
            if (!Equals(rv.GetValue(entity), expectedVersion.Value))
                return null;
            db.Entry(entity).Property(rv.Name).OriginalValue = expectedVersion.Value;
        }
        Apply(m, entity, values, skipPk: true);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException) when (expectedVersion is not null)
        {
            db.Entry(entity).State = EntityState.Detached;
            return null;
        }
        return ToJson(m, entity);
    }

    public async Task<int> DeleteAsync(
        TableCatalog.Table t,
        string key,
        CancellationToken ct = default
    )
    {
        var m = MapOf(t);
        if (!TryKey(m, key, out var k))
            return 0;
        var entity = await Where(Query(m, tracking: true), m, m.Pk, k).FirstOrDefaultAsync(ct);
        if (entity is null)
            return 0;
        db.Remove(entity);
        await db.SaveChangesAsync(ct);
        return 1;
    }

    // ------------------------------------------------------------------ conversões
    private static bool TryKey(Map m, string key, out object? value)
    {
        try
        {
            value = Convert(key, m.Pk.PropertyType);
            return true;
        }
        catch (FormatException)
        {
            value = null;
            return false;
        }
        catch (OverflowException)
        {
            value = null;
            return false;
        }
    }

    private static void Apply(Map m, object entity, JsonObject values, bool skipPk = false)
    {
        foreach (var (k, v) in values)
        {
            var col = m.Col(k) ?? throw new ArgumentException($"Coluna desconhecida {k}");
            var prop = m.Prop(k)!;
            if (skipPk && prop == m.Pk)
                continue;
            prop.SetValue(entity, FromJson(v, prop.PropertyType, col));
        }
    }

    private static bool IsJson(TableCatalog.Column c) =>
        c.Type.StartsWith("JSON", StringComparison.OrdinalIgnoreCase);

    public static JsonObject ToJson(TableCatalog.Table t, object entity) =>
        ToJson(MapOf(t), entity);

    private static JsonObject ToJson(Map m, object entity)
    {
        var o = new JsonObject();
        foreach (var (c, p) in m.Columns)
        {
            var v = p.GetValue(entity);
            o[c.Name.ToLowerInvariant()] = v switch
            {
                null => null,
                string s when IsJson(c) => TryParse(s),
                string s => JsonValue.Create(s),
                Guid g => JsonValue.Create(g.ToString()),
                DateTime d => JsonValue.Create(Iso(d)),
                DateOnly d => JsonValue.Create(d.ToString("yyyy-MM-dd", Inv)),
                char ch => JsonValue.Create(ch.ToString()),
                bool b => JsonValue.Create(b),
                decimal dm => JsonValue.Create(dm),
                int i => JsonValue.Create(i),
                long l => JsonValue.Create(l),
                short sh => JsonValue.Create(sh),
                double db => JsonValue.Create(db),
                byte[] bytes => JsonValue.Create("\\x" + System.Convert.ToHexStringLower(bytes)),
                _ => JsonValue.Create(System.Convert.ToString(v, Inv)),
            };
        }
        // nós baseados em JsonElement (como os lidos da rede/base): GetValue<DateTime>() e afins funcionam sobre o texto ISO
        return JsonNode.Parse(o.ToJsonString())!.AsObject();
    }

    /// <summary>Data/hora ISO 8601 em UTC (+00:00), o formato do protocolo de sincronização.</summary>
    public static string Iso(DateTime d) =>
        DateTime
            .SpecifyKind(d.Kind == DateTimeKind.Local ? d.ToUniversalTime() : d, DateTimeKind.Utc)
            .ToString("yyyy-MM-dd'T'HH:mm:ss.FFFFFF", Inv)
            .TrimEnd('.') + "+00:00";

    private static JsonNode? TryParse(string s)
    {
        try
        {
            return JsonNode.Parse(s);
        }
        catch (JsonException)
        {
            return JsonValue.Create(s);
        }
    }

    private static object? FromJson(JsonNode? n, Type type, TableCatalog.Column col)
    {
        if (n is null)
            return null;
        var t = Nullable.GetUnderlyingType(type) ?? type;
        if (t == typeof(string) && IsJson(col))
            return n.GetValueKind() == JsonValueKind.String
                ? n.GetValue<string>()
                : n.ToJsonString();
        if (n is JsonValue v)
        {
            // valores criados em código (JsonValue.Create(DateTime), etc.): converte-se o valor CLR diretamente
            if (v.GetValue<object>() is var raw and not JsonElement && t != typeof(string))
                return Convert(raw is DateTimeOffset dto ? dto.UtcDateTime : raw, t);
            if (v.GetValue<object>() is DateTime rd && t == typeof(string))
                return Iso(rd);
            if (v.GetValueKind() == JsonValueKind.String)
                return Convert(v.GetValue<string>(), t);
            if (v.GetValueKind() is JsonValueKind.True or JsonValueKind.False)
                return t == typeof(string)
                    ? (v.GetValue<bool>() ? "true" : "false")
                    : Convert(v.GetValue<bool>(), t);
            if (v.GetValueKind() == JsonValueKind.Number)
                return Convert(decimal.Parse(v.ToJsonString(), NumberStyles.Float, Inv), t);
        }
        return Convert(n.ToJsonString(), t);
    }

    private static object? Convert(object? v, Type type)
    {
        if (v is null)
            return null;
        var t = Nullable.GetUnderlyingType(type) ?? type;
        if (t.IsInstanceOfType(v))
            return v;
        var s = v as string;
        if (t == typeof(string))
            return System.Convert.ToString(v, Inv);
        if (t == typeof(Guid))
            return Guid.Parse(s ?? v.ToString()!);
        if (t == typeof(DateTime))
            return s is not null
                ? DateTimeOffset.Parse(s, Inv, DateTimeStyles.AssumeUniversal).UtcDateTime
                : System.Convert.ToDateTime(v, Inv);
        if (t == typeof(DateOnly))
            return s is not null
                ? DateOnly.Parse(s.Length > 10 ? s[..10] : s, Inv)
                : DateOnly.FromDateTime(System.Convert.ToDateTime(v, Inv));
        if (t == typeof(bool))
            return s is not null
                ? s is "true" or "t" or "1" or "TRUE"
                : System.Convert.ToBoolean(v, Inv);
        if (t == typeof(char))
            return s is { Length: > 0 } ? s[0] : System.Convert.ToChar(v, Inv);
        if (t == typeof(decimal))
            return s is not null
                ? decimal.Parse(s, NumberStyles.Float, Inv)
                : System.Convert.ToDecimal(v, Inv);
        if (t == typeof(byte[]))
            return s is not null && s.StartsWith("\\x", StringComparison.Ordinal)
                ? System.Convert.FromHexString(s[2..])
                : System.Convert.FromBase64String(s!);
        return System.Convert.ChangeType(
            s is not null ? decimal.Parse(s, NumberStyles.Float, Inv) : v,
            t,
            Inv
        );
    }
}
