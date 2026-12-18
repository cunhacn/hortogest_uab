/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Globalization;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace HortoGest.Infrastructure.Persistence.Setup;

/// <summary>
/// Carrega um conjunto de dados (db/seed/*.xml — dados de referência e demonstração) no MySQL através do EF Core
/// (ADR-044): as linhas são entidades, com os nomes de colunas físicos e as
/// conversões do provider. Com <c>timeShift</c> as datas avançam os dias decorridos desde a captura do conjunto, para a
/// demonstração estar sempre "atual". Linhas com a mesma chave (ou com a mesma chave natural, "match") são atualizadas.
/// As regras de negócio não correm (os dados já são consistentes, incluindo as linhas derivadas).
/// Formato (db/dataset_xml.py): &lt;dataset name capturedAt&gt;&lt;table name match&gt;&lt;row coluna="valor" null="colunas"&gt;, com os
/// textos longos e os valores JSON em elementos filhos da linha; os valores são texto, convertido para o tipo de cada coluna.
/// </summary>
public static class DatasetLoader
{
    public sealed record Result(int Tables, int Inserted, int Updated);

    public static async Task<Result> LoadAsync(
        DbContext db,
        string path,
        bool timeShift = false,
        CancellationToken ct = default
    )
    {
        var root = XDocument.Parse(await File.ReadAllTextAsync(path, ct)).Root
            ?? throw new InvalidOperationException($"Conjunto de dados vazio: {path}");

        if (root.Name.LocalName != "dataset")
            throw new InvalidOperationException(
                $"Conjunto de dados inválido (esperava <dataset>): {path}"
            );

        var shiftDays = 0;
        if (timeShift && (string?)root.Attribute("capturedAt") is { } c)
            shiftDays = (
                DateTime.UtcNow.Date
                - DateTimeOffset.Parse(c, CultureInfo.InvariantCulture).UtcDateTime.Date
            ).Days;

        var byTable = db
            .Model.GetEntityTypes()
            .Where(e => e.FindAnnotation(PhysicalModel.LogicalTable)?.Value is string)
            .GroupBy(e =>
                ((string)e.FindAnnotation(PhysicalModel.LogicalTable)!.Value!).ToLowerInvariant()
            )
            .ToDictionary(g => g.Key, g => g.First());

        int tables = 0,
            inserted = 0,
            updated = 0;

        db.ChangeTracker.AutoDetectChangesEnabled = false;

        foreach (var t in root.Elements().Where(e => e.Name.LocalName == "table"))
        {
            var name = ((string?)t.Attribute("name") ?? "").ToLowerInvariant();
            if (!byTable.TryGetValue(name, out var et))
                throw new InvalidOperationException(
                    $"Conjunto de dados: tabela sem entidade no modelo ({name})."
                );

            var cols = et.GetProperties()
                .ToDictionary(p => (p.GetColumnName() ?? p.Name).ToLowerInvariant(), p => p);
            string[] match = ((string?)t.Attribute("match") ?? "")
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.ToLowerInvariant())
                .ToArray();

            var pk = et.FindPrimaryKey()!.Properties;
            var existing = await ExistingAsync(
                db,
                et,
                match.Length > 0 ? match.Select(x => cols[x]).ToArray() : pk.ToArray(),
                ct
            );

            tables++;
            foreach (var row in t.Elements().Where(e => e.Name.LocalName == "row"))
            {
                var values = new Dictionary<IProperty, object?>();
                IProperty Col(string n) =>
                    cols.TryGetValue(n.ToLowerInvariant(), out var prop)
                        ? prop
                        : throw new InvalidOperationException(
                            $"Conjunto de dados: coluna desconhecida {name}.{n}."
                        );

                foreach (
                    var a in row.Attributes()
                        .Where(a => !a.IsNamespaceDeclaration && a.Name.LocalName != "null")
                )
                    values[Col(a.Name.LocalName)] = Convert(
                        a.Value,
                        Col(a.Name.LocalName).ClrType,
                        shiftDays
                    );

                foreach (var e in row.Elements())
                    values[Col(e.Name.LocalName)] = Convert(
                        e.Value,
                        Col(e.Name.LocalName).ClrType,
                        shiftDays
                    );

                foreach (
                    var n in ((string?)row.Attribute("null") ?? "").Split(
                        ' ',
                        StringSplitOptions.RemoveEmptyEntries
                    )
                )
                    values[Col(n)] = null;
                var keyProps =
                    match.Length > 0 ? match.Select(x => cols[x]).ToArray() : pk.ToArray();

                var key = KeyOf(keyProps.Select(k => values.GetValueOrDefault(k)));
                if (keyProps.All(values.ContainsKey) && existing.TryGetValue(key, out var found))
                {
                    var entry = db.Entry(found);
                    foreach (var (prop, v) in values.Where(kv => !kv.Key.IsPrimaryKey()))
                        entry.Property(prop.Name).CurrentValue = v;
                    entry.State = EntityState.Modified;
                    updated++;
                }
                else
                {
                    var entity = Activator.CreateInstance(et.ClrType)!;
                    foreach (var (prop, v) in values)
                        prop.PropertyInfo?.SetValue(entity, v);
                    db.Add(entity);
                    inserted++;
                }
            }
        }

        db.ChangeTracker.DetectChanges();
        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();
        db.ChangeTracker.AutoDetectChangesEnabled = true;

        return new Result(tables, inserted, updated);
        
    }

    private static string KeyOf(IEnumerable<object?> parts) =>
        string.Join(
            "\u001f",
            parts.Select(p =>
                p switch
                {
                    null => "",
                    DateTime d => d.ToString("O", CultureInfo.InvariantCulture),
                    IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                    _ => p.ToString(),
                }
            )
        );

    private static async Task<Dictionary<string, object>> ExistingAsync(
        DbContext db,
        IEntityType et,
        IReadOnlyList<IProperty> keys,
        CancellationToken ct
    )
    {
        var list = await (Task<List<object>>)
            typeof(DatasetLoader)
                .GetMethod(
                    nameof(AllAsync),
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static
                )!
                .MakeGenericMethod(et.ClrType)
                .Invoke(null, [db, ct])!;
        var d = new Dictionary<string, object>();
        foreach (var e in list)
            d[KeyOf(keys.Select(k => k.PropertyInfo!.GetValue(e)))] = e;
        return d;
    }

    private static async Task<List<object>> AllAsync<T>(DbContext db, CancellationToken ct)
        where T : class => (await db.Set<T>().ToListAsync(ct)).Cast<object>().ToList();

    private static object? Convert(string v, Type type, int shiftDays)
    {
        var t = Nullable.GetUnderlyingType(type) ?? type;
        var inv = CultureInfo.InvariantCulture;
        if (t == typeof(string))
            return v;
        if (t == typeof(Guid))
            return Guid.Parse(v);
        if (t == typeof(DateTime))
            return DateTimeOffset.Parse(v, inv).UtcDateTime.AddDays(shiftDays);
        if (t == typeof(DateOnly))
            return DateOnly.Parse(v, inv).AddDays(shiftDays);
        if (t == typeof(bool))
            return v is "true" or "1" or "True";
        if (t == typeof(int))
            return int.Parse(v, inv);
        if (t == typeof(long))
            return long.Parse(v, inv);
        if (t == typeof(short))
            return short.Parse(v, inv);
        if (t == typeof(decimal))
            return decimal.Parse(v, NumberStyles.Float, inv);
        if (t == typeof(double))
            return double.Parse(v, NumberStyles.Float, inv);
        if (t == typeof(char))
            return v[0];
        if (t == typeof(byte[]))
            return v.StartsWith("\\x", StringComparison.Ordinal)
                ? System.Convert.FromHexString(v[2..])
                : System.Convert.FromBase64String(v);
        throw new NotSupportedException($"Conjunto de dados: tipo {t.Name} não suportado.");
    }
}
