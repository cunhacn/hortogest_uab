/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Imputação de recebimentos — Imputação de cada recebimento às faturas em dívida (conta corrente do comprador).
/// </summary>
public partial class PaymentAllocation
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public Guid PalUid { get; set; }

    /// <summary>
    /// Recebimento.
    /// </summary>
    public Guid PalPayUid { get; set; }

    /// <summary>
    /// Fatura liquidada.
    /// </summary>
    public Guid PalSdcUid { get; set; }

    /// <summary>
    /// Montante imputado.
    /// </summary>
    public decimal PalAmount { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool PalIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? PalOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime PalCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? PalCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? PalUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? PalUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int PalRowVersion { get; set; }

    public virtual Device? PalOriginDev { get; set; }

    public virtual Payment PalPayU { get; set; } = null!;

    public virtual SalesDocument PalSdcU { get; set; } = null!;
}
