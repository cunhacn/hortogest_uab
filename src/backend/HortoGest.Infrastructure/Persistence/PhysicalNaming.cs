/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Persistence;

/// <summary>
/// Nomes físicos no MySQL. O nome lógico é <c>esquema.TABELA</c> e <c>PREFIXO_COLUNA</c> (em inglês, db/model); o MySQL
/// não tem esquemas dentro de uma base, por isso o subsistema entra no nome da tabela: <c>fps.VESSEL</c> → <c>fps_vessel</c>,
/// <c>VSL_NAME</c> → <c>vsl_name</c> (minúsculas: os nomes de tabelas são sensíveis a maiúsculas no Linux).
/// O gerador de DDL (db/dialects.py) aplica as mesmas regras.
/// </summary>
public static class PhysicalNaming
{
    /// <summary>Limite de comprimento dos identificadores do MySQL (nomes de restrições e índices são cortados).</summary>
    public const int MaxIdentifier = 64;

    /// <summary>Nome físico de uma tabela ou vista.</summary>
    public static string Table(string? schema, string table)
    {
        var t = table.ToLowerInvariant();
        return schema is null ? t : $"{schema.ToLowerInvariant()}_{t}";
    }

    /// <summary>Nome físico de uma coluna.</summary>
    public static string Column(string column) => column.ToLowerInvariant();

    /// <summary>Nome de uma restrição ou índice: minúsculas, cortado ao limite do MySQL.</summary>
    public static string Constraint(string name)
    {
        var n = name.ToLowerInvariant();
        return n.Length <= MaxIdentifier ? n : n[..MaxIdentifier];
    }
}
