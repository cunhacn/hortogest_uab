/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HortoGest.Platform.Data;

/// <summary>
/// Metadados das tabelas lidos do dicionário de dados gerado (db/out/model.json, incorporado como recurso).
/// Usados pelos serviços genéricos de tabelas de apoio e de sincronização, que só aceitam nomes de tabelas
/// e colunas que constam deste catálogo (nunca texto livre vindo do cliente).
/// </summary>
public sealed class TableCatalog
{
    public sealed record Column(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("type")] string Type,
        [property: JsonPropertyName("null")] bool Nullable,
        [property: JsonPropertyName("default")] string? Default,
        [property: JsonPropertyName("fk")] string? Fk,
        [property: JsonPropertyName("desc")] string Description,
        [property: JsonPropertyName("pk")] bool Pk,
        [property: JsonPropertyName("check")] string? Check = null,
        [property: JsonPropertyName("unique")] bool Unique = false,
        [property: JsonPropertyName("validator")] string? Validator = null,
        [property: JsonPropertyName("label")] string? Label = null
    );

    public sealed record Table(
        [property: JsonPropertyName("schema")] string Schema,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("prefix")] string Prefix,
        [property: JsonPropertyName("logical")] string Logical,
        [property: JsonPropertyName("desc")] string Description,
        [property: JsonPropertyName("kind")] string Kind,
        [property: JsonPropertyName("sync")] bool Sync,
        [property: JsonPropertyName("pk")] string Pk,
        [property: JsonPropertyName("cols")] IReadOnlyList<Column> Columns,
        [property: JsonPropertyName("origin")] string? Origin = null
    )
    {
        public string Qualified => $"{Schema}.{Name.ToLowerInvariant()}";
        public string PkColumn => Pk.ToLowerInvariant();

        public bool HasColumn(string c) =>
            Columns.Any(x => x.Name.Equals(c, StringComparison.OrdinalIgnoreCase));

        public Column? Col(string c) =>
            Columns.FirstOrDefault(x => x.Name.Equals(c, StringComparison.OrdinalIgnoreCase));

        public bool IsAuditColumn(string c) =>
            c.EndsWith("_CREATED_AT", StringComparison.OrdinalIgnoreCase)
            || c.EndsWith("_CREATED_BY", StringComparison.OrdinalIgnoreCase)
            || c.EndsWith("_UPDATED_AT", StringComparison.OrdinalIgnoreCase)
            || c.EndsWith("_UPDATED_BY", StringComparison.OrdinalIgnoreCase)
            || c.EndsWith("_ROW_VERSION", StringComparison.OrdinalIgnoreCase);
    }

    private readonly Dictionary<string, Table> _tables;

    public TableCatalog()
    {
        using var s = Assembly
            .GetExecutingAssembly()
            .GetManifestResourceStream("HortoGest.Platform.model.json")
            ?? throw new InvalidOperationException("model.json não incorporado");
        var list = JsonSerializer.Deserialize<List<Table>>(s) ?? [];
        _tables = list.ToDictionary(t => t.Name, StringComparer.OrdinalIgnoreCase);
    }

    public Table? Find(string name) => _tables.GetValueOrDefault(name);

    public Table Get(string name) => Find(name) ?? throw new KeyError(name);

    public IEnumerable<Table> All => _tables.Values;

    public sealed class KeyError(string name) : Exception($"Tabela desconhecida: {name}");
}
