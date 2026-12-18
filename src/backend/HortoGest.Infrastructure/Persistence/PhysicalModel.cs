/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Persistence.Keys;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace HortoGest.Infrastructure.Persistence;

/// <summary>
/// Ajusta o modelo do EF Core ao esquema MySQL gerado de db/model: nomes físicos (<see cref="PhysicalNaming"/>), tipos e
/// valores por omissão definidos pelo DDL (não pelo modelo), chaves geradas pela aplicação (UUID v7 e tabela de chaves,
/// para os registos criados sem rede nos tablets e no POS) e datas sempre em UTC.
/// É aplicado no fim do OnModelCreating de cada DbContext do HortoGest.
/// </summary>
public static class PhysicalModel
{
    /// <summary>Anotação: a propriedade tinha DEFAULT now() — a aplicação preenche-a com a hora UTC na inserção.</summary>
    public const string DefaultNow = "HortoGest:DefaultNow";

    /// <summary>Anotação com o nome lógico (esquema.tabela) — usada pela tabela de chaves e pelas regras.</summary>
    public const string LogicalTable = "HortoGest:LogicalTable";

    private static readonly ValueConverter<DateTime, DateTime> Utc = new(
        v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc)
    );
    private static readonly ValueConverter<DateTime?, DateTime?> UtcN = new(
        v =>
            v == null ? v
            : v.Value.Kind == DateTimeKind.Utc ? v
            : v.Value.ToUniversalTime(),
        v => v == null ? v : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc)
    );

    /// <param name="keyTable">Tabela de chaves do contexto (esquema.tabela:PREFIXO), ex.: plt.key_sequence:KSQ.</param>
    public static void Apply(ModelBuilder mb, string keyTable, params Type[] ignore) =>
        Apply(mb, keyTable, true, ignore);

    /// <param name="physicalNames">Falso para modelos de terceiros (Identity): mantêm os nomes do EF Core, só perdem o esquema.</param>
    public static void Apply(
        ModelBuilder mb,
        string keyTable,
        bool physicalNames,
        params Type[] ignore
    )
    {
        foreach (var t in ignore)
            mb.Ignore(t);
        var model = mb.Model;
        // tabela de junção muitos-para-muitos que fica órfã quando as entidades do Identity são ignoradas
        foreach (
            var orphan in model
                .GetEntityTypes()
                .Where(e =>
                    e.HasSharedClrType
                    && e.Name.StartsWith("AspNet", StringComparison.Ordinal)
                    && ignore.Length > 0
                )
                .ToList()
        )
            model.RemoveEntityType(orphan);
        model.SetAnnotation(KeyAllocator.KeyTableAnnotation, keyTable);
        foreach (var et in model.GetEntityTypes().ToList())
        {
            if (et.IsOwned())
                continue;
            var view = et.GetViewName();
            var schema = view is not null ? et.GetViewSchema() : et.GetSchema();
            var table = view ?? et.GetTableName() ?? et.ClrType.Name;
            et.SetAnnotation(LogicalTable, schema is null ? table : $"{schema}.{table}");

            if (physicalNames)
                MapPhysical(et, schema, table, view is not null);
            else if (view is not null)
                et.SetViewSchema(null);
            else
                et.SetSchema(null);

            var pk = et.FindPrimaryKey();
            foreach (var p in et.GetProperties())
            {
                // valores por omissão: definidos pelo DDL e preenchidos pela aplicação (now() → hora UTC na inserção)
                if (p.GetDefaultValueSql() is { } sql)
                {
                    if (sql.Contains("now()", StringComparison.OrdinalIgnoreCase))
                        p.SetAnnotation(DefaultNow, true);
                    p.SetDefaultValueSql(null);
                }
                if (p.FindAnnotation(RelationalAnnotationNames.DefaultValue) is not null)
                    p.SetDefaultValue(null);
                var single = pk is { Properties.Count: 1 } && pk.Properties[0] == p;
                if (single && !p.IsForeignKey())
                    ConfigureKey(p);
                else if (p.Name.EndsWith("RowVersion", StringComparison.Ordinal))
                {
                    p.IsConcurrencyToken = true; // incrementado pela aplicação (RowStamping), não por trigger
                    p.ValueGenerated = ValueGenerated.Never;
                }
                else if (!p.IsKey())
                    p.ValueGenerated = ValueGenerated.Never;
                if (!single)
                    ClearStrategies(p);
                // datas e horas em UTC: o MySQL (DATETIME) devolve-as sem fuso
                if (p.ClrType == typeof(DateTime))
                    p.SetValueConverter(Utc);
                else if (p.ClrType == typeof(DateTime?))
                    p.SetValueConverter(UtcN);
                // tipos do modelo de origem: o tipo MySQL vem do DDL (db/out/mysql)
                if (p.GetColumnType() is { } ct && IsForeignType(ct))
                    p.SetColumnType(null);
            }
        }
        model.SetDefaultSchema(null);
    }

    private static bool IsForeignType(string t) =>
        t.StartsWith("jsonb", StringComparison.OrdinalIgnoreCase)
        || t.StartsWith("timestamp with", StringComparison.OrdinalIgnoreCase)
        || t.Equals("uuid", StringComparison.OrdinalIgnoreCase)
        || t.Equals("bpchar", StringComparison.OrdinalIgnoreCase)
        || t.Equals("text", StringComparison.OrdinalIgnoreCase)
        || t.StartsWith("character", StringComparison.OrdinalIgnoreCase)
        || t.Equals("bytea", StringComparison.OrdinalIgnoreCase)
        || t.StartsWith("timestamptz", StringComparison.OrdinalIgnoreCase);

    /// <summary>Chave simples: UUID v7 gerado na aplicação, ou inteiro da tabela de chaves (sem AUTO_INCREMENT).</summary>
    private static void ConfigureKey(IMutableProperty p)
    {
        var t = Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType;
        if (t == typeof(Guid))
        {
            p.ValueGenerated = ValueGenerated.OnAdd;
            p.SetValueGeneratorFactory((_, _) => new GuidV7Generator());
        }
        else if (t == typeof(int) || t == typeof(long) || t == typeof(short))
        {
            p.ValueGenerated = ValueGenerated.OnAdd;
            p.SetValueGeneratorFactory((prop, type) => KeyValueGenerator.For(prop, type));
            // explícito: sem AUTO_INCREMENT (a convenção do provider voltaria a ativá-lo na finalização do modelo)
            Microsoft.EntityFrameworkCore.MySqlPropertyExtensions.SetValueGenerationStrategy(
                p,
                Microsoft.EntityFrameworkCore.Metadata.MySqlValueGenerationStrategy.None
            );
        }
        else
            p.ValueGenerated = ValueGenerated.Never;
    }

    /// <summary>Retira as estratégias de geração herdadas do modelo de origem (IDENTITY, SERIAL, AUTO_INCREMENT).</summary>
    private static void ClearStrategies(IMutableProperty p)
    {
        foreach (
            var a in p.GetAnnotations()
                .Where(a =>
                    a.Name.EndsWith(":ValueGenerationStrategy", StringComparison.Ordinal)
                    || a.Name.EndsWith(":IdentityOptions", StringComparison.Ordinal)
                    || a.Name.EndsWith(":IdentitySeed", StringComparison.Ordinal)
                    || a.Name.EndsWith(":IdentityIncrement", StringComparison.Ordinal)
                    || a.Name.EndsWith(":Autoincrement", StringComparison.Ordinal)
                )
                .ToList()
        )
            p.RemoveAnnotation(a.Name);
    }

    private static void MapPhysical(
        IMutableEntityType et,
        string? schema,
        string table,
        bool isView
    )
    {
        var pt = PhysicalNaming.Table(schema, table);
        if (isView)
        {
            et.SetViewName(pt);
            et.SetViewSchema(null);
        }
        else
        {
            et.SetTableName(pt);
            et.SetSchema(null);
        }
        foreach (var p in et.GetProperties())
            if (p.GetColumnName() is { } c)
                p.SetColumnName(PhysicalNaming.Column(c));
        if (et.FindPrimaryKey() is { } pk && pk.GetName() is { } pkn)
            pk.SetName(PhysicalNaming.Constraint(pkn));
        foreach (var k in et.GetKeys().Where(k => !k.IsPrimaryKey()))
            if (k.GetName() is { } kn)
                k.SetName(PhysicalNaming.Constraint(kn));
        foreach (var fk in et.GetForeignKeys())
            if (fk.GetConstraintName() is { } fn)
                fk.SetConstraintName(PhysicalNaming.Constraint(fn));
        foreach (var ix in et.GetIndexes())
        {
            if (ix.GetDatabaseName() is { } ixn)
                ix.SetDatabaseName(PhysicalNaming.Constraint(ixn));
            ix.SetFilter(null); // índices com filtro: definidos no DDL (db/dialects.py)
        }
    }
}
