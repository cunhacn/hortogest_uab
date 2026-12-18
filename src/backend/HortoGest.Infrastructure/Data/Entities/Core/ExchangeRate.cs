/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Core;

/// <summary>
/// Taxas de câmbio — Taxas de câmbio diárias (fonte de referência: Banco Nacional de Angola) para converter custos em moeda estrangeira para AOA.
/// </summary>
public partial class ExchangeRate
{
    /// <summary>
    /// Identificador da taxa.
    /// </summary>
    public int ExrId { get; set; }

    /// <summary>
    /// Moeda de origem.
    /// </summary>
    public string ExrFromCurCode { get; set; } = null!;

    /// <summary>
    /// Moeda de destino (normalmente AOA).
    /// </summary>
    public string ExrToCurCode { get; set; } = null!;

    /// <summary>
    /// Data de referência da taxa.
    /// </summary>
    public DateOnly ExrRateDate { get; set; }

    /// <summary>
    /// Unidades da moeda de destino por 1 unidade da moeda de origem.
    /// </summary>
    public decimal ExrRate { get; set; }

    /// <summary>
    /// Fonte da taxa (ex.: BNA).
    /// </summary>
    public string ExrSource { get; set; } = null!;

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime ExrCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? ExrCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? ExrUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? ExrUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int ExrRowVersion { get; set; }

    public virtual Currency ExrFromCurCodeNavigation { get; set; } = null!;

    public virtual Currency ExrToCurCodeNavigation { get; set; } = null!;
}
