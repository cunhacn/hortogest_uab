/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fps;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Reconciliação do lote — Reconciliação do lote com a pesca de origem (UC-FSS-10): desembarcado = vendido + quinhão + barcos de apoio + outras saídas.
/// </summary>
public partial class LotReconciliation
{
    /// <summary>
    /// Identificador (UUID v7, pode nascer offline).
    /// </summary>
    public Guid LrcUid { get; set; }

    /// <summary>
    /// Lote.
    /// </summary>
    public Guid LrcLndUid { get; set; }

    /// <summary>
    /// Pesca de origem.
    /// </summary>
    public Guid LrcFisUid { get; set; }

    /// <summary>
    /// Captura estimada a bordo (porões).
    /// </summary>
    public decimal? LrcEstimatedKg { get; set; }

    /// <summary>
    /// Caixas desembarcadas.
    /// </summary>
    public decimal LrcLandedBoxes { get; set; }

    /// <summary>
    /// Caixas justificadas (vendas, quinhão, apoio, outras saídas).
    /// </summary>
    public decimal LrcAccountedBoxes { get; set; }

    /// <summary>
    /// Diferença (desembarcado − justificado).
    /// </summary>
    public decimal LrcDifferenceBoxes { get; set; }

    /// <summary>
    /// Data/hora (UTC) da reconciliação.
    /// </summary>
    public DateTime LrcReconciledAt { get; set; }

    /// <summary>
    /// Utilizador (Financeiro).
    /// </summary>
    public Guid? LrcReconciledBy { get; set; }

    /// <summary>
    /// Observações.
    /// </summary>
    public string? LrcRemarks { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime LrcCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? LrcCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? LrcUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? LrcUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int LrcRowVersion { get; set; }

    public virtual Landing LrcLndU { get; set; } = null!;

    public virtual Fishing LrcFisU { get; set; } = null!;
}
