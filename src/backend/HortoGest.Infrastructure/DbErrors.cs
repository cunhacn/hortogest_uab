/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.RegularExpressions;
using HortoGest.Domain.Shared;
using MySqlConnector;

namespace HortoGest.Infrastructure;

/// <summary>
/// Converte os erros de restrições do MySQL (UNIQUE, CHECK, FK, NOT NULL, tamanho) em violações de regras com código,
/// para a API devolver Problem Details legíveis (capítulo 9 da especificação). As regras de negócio propriamente ditas são
/// <see cref="DomainException"/> lançadas pelas regras da aplicação (ADR-041); aqui ficam só as restrições declarativas
/// do esquema (a última linha de defesa). Códigos: MySQL 8.4 Reference Manual, «Server Error Message Reference».
/// </summary>
public static partial class DbErrors
{
    /// <summary>Restrições da base de dados que materializam regras de negócio identificadas (mensagem clara para o utilizador).</summary>
    private static readonly Dictionary<string, RuleViolation> Known = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ["ux_exp_supplier_doc"] = new(
            "EMSR-009",
            "Já existe uma despesa com o mesmo fornecedor e número de documento."
        ),
        ["ck_exp_sod"] = new(
            "EMSR-002",
            "Quem submete uma despesa não a pode aprovar nem rejeitar."
        ),
        ["ck_exp_reject"] = new("EMSR-002", "A rejeição exige motivo."),
        ["ck_pyr_sod"] = new(
            "EMS-RF-007",
            "O processamento tem de ser aprovado por quem não o preparou."
        ),
        ["ck_pds_dist"] = new(
            "EMSR-008",
            "O montante a distribuir não pode exceder o resultado menos as retenções."
        ),
        ["uq_expense_approval_exp_uid_round_level"] = new(
            "EMSR-003",
            "Este nível de aprovação já foi decidido."
        ),
    };

    public enum Kind
    {
        Unique,
        Check,
        ForeignKey,
        NotNull,
        Length,
        Format,
        Other,
    }

    /// <summary>Classificação neutra de um erro do driver: tipo, nome da restrição (minúsculas) e mensagem.</summary>
    public sealed record DbError(Kind Kind, string? Constraint, string Message);

    public static DbError? Classify(Exception ex)
    {
        for (var e = ex; e is not null; e = e.InnerException)
        {
            switch (e)
            {
                case MySqlException my:
                    return (int)my.ErrorCode switch
                    {
                        1062 => new(Kind.Unique, Name(my.Message, MySqlKey()), my.Message),
                        3819 or 4025 => new(
                            Kind.Check,
                            Name(my.Message, BackOrSingle()),
                            my.Message
                        ),
                        1451 or 1452 => new(
                            Kind.ForeignKey,
                            Name(my.Message, MySqlFk()),
                            my.Message
                        ),
                        1048 => new(Kind.NotNull, Name(my.Message, BackOrSingle()), my.Message),
                        1406 => new(Kind.Length, null, my.Message),
                        1292 or 1366 => new(Kind.Format, null, my.Message),
                        _ => new(Kind.Other, null, my.Message),
                    };
            }
        }
        return null;
    }

    private static string? Name(string message, Regex rx) =>
        rx.Match(message) is { Success: true } m ? m.Groups[1].Value.ToLowerInvariant() : null;

    public static IReadOnlyList<RuleViolation>? ToViolations(Exception ex)
    {
        if (ex is DomainException de)
            return de.Violations;
        var e = Classify(ex);
        if (e is null || e.Kind == Kind.Other)
            return null;
        // o MySQL indica o índice com o nome da tabela: tabela.nome
        var name =
            e.Constraint is { } c && c.Contains('.') ? c[(c.LastIndexOf('.') + 1)..] : e.Constraint;
        if (
            name is not null
            && Known.TryGetValue(name, out var rule)
            && e.Kind is Kind.Check or Kind.Unique
        )
            return [rule];
        return e.Kind switch
        {
            Kind.Check =>
            [
                new RuleViolation(
                    "CHECK",
                    name is null
                        ? "O registo não respeita as regras de validação da base de dados."
                        : $"Restrição de verificação violada: {name}."
                ),
            ],
            Kind.Unique =>
            [
                new RuleViolation("UNIQUE", $"Já existe um registo com o mesmo valor ({name})."),
            ],
            Kind.ForeignKey =>
            [
                new RuleViolation("FK", $"Referência inválida ou registo em uso ({name})."),
            ],
            Kind.NotNull =>
            [
                new RuleViolation("REQUIRED", $"Campo obrigatório em falta ({name})."),
            ],
            Kind.Length => [new RuleViolation("LENGTH", "Texto demasiado longo para o campo.")],
            Kind.Format =>
            [
                new RuleViolation("FORMAT", $"Valor com formato inválido: {e.Message}"),
            ],
            _ => null,
        };
    }

    [GeneratedRegex("""for key '(.+?)'""", RegexOptions.IgnoreCase)]
    private static partial Regex MySqlKey();

    [GeneratedRegex("""CONSTRAINT `(.+?)`""")]
    private static partial Regex MySqlFk();

    [GeneratedRegex("""[`'](.+?)[`']""")]
    private static partial Regex BackOrSingle();
}
