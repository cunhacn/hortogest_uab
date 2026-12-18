/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Impressão do documento — Cada impressão do talão ou do PDF (UC-FSS-14); a partir da segunda é uma 2.ª via.
/// </summary>
public partial class PrintRecord
{
    /// <summary>
    /// Identificador (UUID v7, pode nascer offline).
    /// </summary>
    public Guid PrrUid { get; set; }

    /// <summary>
    /// Documento.
    /// </summary>
    public Guid PrrSdcUid { get; set; }

    /// <summary>
    /// Data/hora (UTC).
    /// </summary>
    public DateTime PrrPrintedAt { get; set; }

    /// <summary>
    /// Utilizador.
    /// </summary>
    public Guid? PrrPrintedBy { get; set; }

    /// <summary>
    /// Canal: POS ou WEB.
    /// </summary>
    public string PrrChannel { get; set; } = null!;

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool PrrIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? PrrOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime PrrCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? PrrCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? PrrUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? PrrUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int PrrRowVersion { get; set; }

    public virtual SalesDocument PrrSdcU { get; set; } = null!;

    public virtual Device? PrrOriginDev { get; set; }
}
