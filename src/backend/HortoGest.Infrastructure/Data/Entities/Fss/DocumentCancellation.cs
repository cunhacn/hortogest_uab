/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Anulação do documento — Anulação de um documento de venda com motivo (UC-FSS-08b). O estado A do documento é derivado; a anulação é comunicada à AGT.
/// </summary>
public partial class DocumentCancellation
{
    /// <summary>
    /// Identificador (UUID v7, pode nascer offline).
    /// </summary>
    public Guid DcaUid { get; set; }

    /// <summary>
    /// Documento anulado.
    /// </summary>
    public Guid DcaSdcUid { get; set; }

    /// <summary>
    /// Motivo da anulação.
    /// </summary>
    public string DcaReason { get; set; } = null!;

    /// <summary>
    /// Data/hora (UTC) da anulação.
    /// </summary>
    public DateTime DcaCancelledAt { get; set; }

    /// <summary>
    /// Utilizador (Financeiro ou Direção).
    /// </summary>
    public Guid? DcaCancelledBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime DcaCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? DcaCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? DcaUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? DcaUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int DcaRowVersion { get; set; }

    public virtual SalesDocument DcaSdcU { get; set; } = null!;
}
