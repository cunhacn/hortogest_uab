/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Ems;

/// <summary>
/// Tabela do IRT (Grupo A) — Escalões do Imposto sobre os Rendimentos do Trabalho, Grupo A — Código do IRT (Lei n.º 18/14) com as alterações da Lei n.º 28/20 e da Lei n.º 14/25 (OGE 2026). IRT = parcela fixa + (matéria coletável − excesso) × taxa.
/// </summary>
public partial class IrtBracket
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int ItbId { get; set; }

    /// <summary>
    /// Início de vigência da tabela.
    /// </summary>
    public DateOnly ItbValidFrom { get; set; }

    /// <summary>
    /// Limite inferior do escalão (exclusivo, exceto o 1.º).
    /// </summary>
    public decimal ItbLowerAoa { get; set; }

    /// <summary>
    /// Limite superior do escalão (inclusivo; nulo = sem limite).
    /// </summary>
    public decimal? ItbUpperAoa { get; set; }

    /// <summary>
    /// Parcela fixa.
    /// </summary>
    public decimal ItbFixedAoa { get; set; }

    /// <summary>
    /// Taxa marginal.
    /// </summary>
    public decimal ItbRatePct { get; set; }

    /// <summary>
    /// Valor sobre cujo excesso se aplica a taxa.
    /// </summary>
    public decimal ItbExcessOverAoa { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime ItbCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? ItbCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? ItbUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? ItbUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int ItbRowVersion { get; set; }
}
