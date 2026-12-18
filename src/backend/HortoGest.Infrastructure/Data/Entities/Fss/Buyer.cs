/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Compradores (peixeiras) — Registo dos compradores, em especial peixeiras, incluindo autorização e limite de crédito (FSSR-001). Origem: BUYER do SQLite.
/// </summary>
public partial class Buyer
{
    /// <summary>
    /// Identificador (pode ser criado no POS durante uma venda).
    /// </summary>
    public Guid BuyUid { get; set; }

    /// <summary>
    /// Código curto do comprador (impresso no talão).
    /// </summary>
    public string BuyCode { get; set; } = null!;

    /// <summary>
    /// Nome completo.
    /// </summary>
    public string BuyFullName { get; set; } = null!;

    /// <summary>
    /// Nome pelo qual é conhecida na praça.
    /// </summary>
    public string? BuyNickname { get; set; }

    /// <summary>
    /// Sexo (ISO/IEC 5218).
    /// </summary>
    public short BuySex { get; set; }

    /// <summary>
    /// NIF. Quando ausente, as faturas usam o NIF genérico de consumidor final definido pela AGT.
    /// </summary>
    public string? BuyTaxId { get; set; }

    /// <summary>
    /// Tipo de documento de identificação.
    /// </summary>
    public int? BuyIdtId { get; set; }

    /// <summary>
    /// Número do documento de identificação.
    /// </summary>
    public string? BuyIdDocNo { get; set; }

    /// <summary>
    /// Telefone principal (E.164).
    /// </summary>
    public string? BuyPhone1 { get; set; }

    /// <summary>
    /// Telefone alternativo (E.164).
    /// </summary>
    public string? BuyPhone2 { get; set; }

    /// <summary>
    /// Empresa, quando o comprador é institucional.
    /// </summary>
    public int? BuyCpyId { get; set; }

    /// <summary>
    /// Província de atividade.
    /// </summary>
    public string? BuySubCode { get; set; }

    /// <summary>
    /// Mercado/praça onde revende.
    /// </summary>
    public string? BuyMarketName { get; set; }

    /// <summary>
    /// Fotografia (identificação visual na doca).
    /// </summary>
    public Guid? BuyPhotoAttUid { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool BuyIsActive { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool BuyIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? BuyOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime BuyCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? BuyCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? BuyUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? BuyUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int BuyRowVersion { get; set; }

    public virtual Company? BuyCpy { get; set; }

    public virtual IdDocumentType? BuyIdt { get; set; }

    public virtual Device? BuyOriginDev { get; set; }

    public virtual Attachment? BuyPhotoAttU { get; set; }

    public virtual AdminSubdivision? BuySubCodeNavigation { get; set; }

    public virtual ICollection<Payment> Payment { get; set; } = new List<Payment>();

    public virtual ICollection<SalesDocument> SalesDocument { get; set; } =
        new List<SalesDocument>();

    public virtual ICollection<BuyerCredit> BuyerCredit { get; set; } = new List<BuyerCredit>();

    /// <summary>Estado derivado (vista fss.vw_buyer_credit_status, ADR-053).</summary>
    public virtual VwBuyerCreditStatus? CreditView { get; set; }
}
