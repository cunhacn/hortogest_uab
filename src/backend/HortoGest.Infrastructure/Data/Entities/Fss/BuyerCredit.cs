/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Crédito do comprador — Autorização de crédito de um comprador pela Direção (UC-FSS-09a): limite, prazo e validade. Vale a autorização mais recente em vigor.
/// </summary>
public partial class BuyerCredit
{
    /// <summary>
    /// Identificador (UUID v7, pode nascer offline).
    /// </summary>
    public Guid BcrUid { get; set; }

    /// <summary>
    /// Comprador.
    /// </summary>
    public Guid BcrBuyUid { get; set; }

    /// <summary>
    /// Limite de crédito (0 = sem crédito).
    /// </summary>
    public decimal BcrCreditLimit { get; set; }

    /// <summary>
    /// Prazo de pagamento, em dias.
    /// </summary>
    public short BcrTermDays { get; set; }

    /// <summary>
    /// Início da validade.
    /// </summary>
    public DateOnly BcrValidFrom { get; set; }

    /// <summary>
    /// Fim da validade.
    /// </summary>
    public DateOnly? BcrValidTo { get; set; }

    /// <summary>
    /// Utilizador da Direção que autorizou.
    /// </summary>
    public Guid BcrAuthorizedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da autorização.
    /// </summary>
    public DateTime BcrAuthorizedAt { get; set; }

    /// <summary>
    /// Justificação.
    /// </summary>
    public string? BcrReason { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool BcrIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? BcrOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime BcrCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? BcrCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? BcrUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? BcrUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int BcrRowVersion { get; set; }

    public virtual Buyer BcrBuyU { get; set; } = null!;

    public virtual Device? BcrOriginDev { get; set; }
}
