/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Linhas dos documentos de venda — Linhas de produto com preços, descontos e impostos (estrutura lines[] da AGT).
/// </summary>
public partial class SalesDocumentLine
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public Guid SdlUid { get; set; }

    /// <summary>
    /// Documento.
    /// </summary>
    public Guid SdlSdcUid { get; set; }

    /// <summary>
    /// Número da linha (sequencial a partir de 1).
    /// </summary>
    public short SdlLineNo { get; set; }

    /// <summary>
    /// Produto.
    /// </summary>
    public int SdlPrdId { get; set; }

    /// <summary>
    /// Código do produto no momento da venda (productCode).
    /// </summary>
    public string SdlProductCode { get; set; } = null!;

    /// <summary>
    /// Descrição (productDescription).
    /// </summary>
    public string SdlDescription { get; set; } = null!;

    /// <summary>
    /// Quantidade.
    /// </summary>
    public decimal SdlQuantity { get; set; }

    /// <summary>
    /// Unidade (unitOfMeasure).
    /// </summary>
    public string SdlUomCode { get; set; } = null!;

    /// <summary>
    /// Preço unitário antes de descontos e impostos (unitPriceBase).
    /// </summary>
    public decimal SdlUnitPriceBase { get; set; }

    /// <summary>
    /// Desconto total da linha.
    /// </summary>
    public decimal SdlDiscountAmount { get; set; }

    /// <summary>
    /// Preço unitário após desconto, sem impostos (unitPrice).
    /// </summary>
    public decimal SdlUnitPrice { get; set; }

    /// <summary>
    /// Desconto de liquidação (settlementAmount).
    /// </summary>
    public decimal SdlSettlementAmount { get; set; }

    /// <summary>
    /// Valor líquido da linha (quantidade × preço unitário).
    /// </summary>
    public decimal SdlLineNetAmount { get; set; }

    /// <summary>
    /// Taxa de imposto aplicada.
    /// </summary>
    public int SdlTxrId { get; set; }

    /// <summary>
    /// Percentagem do imposto no momento da venda.
    /// </summary>
    public decimal SdlTaxPercent { get; set; }

    /// <summary>
    /// Imposto da linha (arredondado ao cêntimo superior, conforme AGT).
    /// </summary>
    public decimal SdlTaxAmount { get; set; }

    /// <summary>
    /// Motivo de isenção (obrigatório se taxa ISE).
    /// </summary>
    public string? SdlTxeCode { get; set; }

    /// <summary>
    /// Linha do documento de origem (NC/ND).
    /// </summary>
    public Guid? SdlReferenceSdlUid { get; set; }

    /// <summary>
    /// Supervisor que autorizou o preço abaixo do mínimo (FSSR-006).
    /// </summary>
    public Guid? SdlPriceApprovedBy { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool SdlIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? SdlOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime SdlCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? SdlCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? SdlUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? SdlUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int SdlRowVersion { get; set; }

    public virtual ICollection<SalesDocumentLine> InverseSdlReferenceSdlU { get; set; } =
        new List<SalesDocumentLine>();

    public virtual Device? SdlOriginDev { get; set; }

    public virtual Product SdlPrd { get; set; } = null!;

    public virtual AppUser? SdlPriceApprovedByNavigation { get; set; }

    public virtual SalesDocumentLine? SdlReferenceSdlU { get; set; }

    public virtual SalesDocument SdlSdcU { get; set; } = null!;

    public virtual TaxExemptionReason? SdlTxeCodeNavigation { get; set; }

    public virtual TaxRate SdlTxr { get; set; } = null!;

    public virtual UnitOfMeasure SdlUomCodeNavigation { get; set; } = null!;
}
