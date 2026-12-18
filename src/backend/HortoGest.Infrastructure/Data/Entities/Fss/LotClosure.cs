/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Fecho do lote — Fecho do lote desembarcado (UC-FSS-15); uma reabertura justificada marca o fecho como reaberto.
/// </summary>
public partial class LotClosure
{
    /// <summary>
    /// Identificador (UUID v7, pode nascer offline).
    /// </summary>
    public Guid LclUid { get; set; }

    /// <summary>
    /// Lote.
    /// </summary>
    public Guid LclLndUid { get; set; }

    /// <summary>
    /// Data/hora (UTC) do fecho.
    /// </summary>
    public DateTime LclClosedAt { get; set; }

    /// <summary>
    /// Utilizador que fechou.
    /// </summary>
    public Guid? LclClosedBy { get; set; }

    /// <summary>
    /// Data/hora da reabertura.
    /// </summary>
    public DateTime? LclReopenedAt { get; set; }

    /// <summary>
    /// Motivo da reabertura.
    /// </summary>
    public string? LclReopenReason { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool LclIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? LclOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime LclCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? LclCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? LclUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? LclUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int LclRowVersion { get; set; }

    public virtual Landing LclLndU { get; set; } = null!;

    public virtual Device? LclOriginDev { get; set; }
}
