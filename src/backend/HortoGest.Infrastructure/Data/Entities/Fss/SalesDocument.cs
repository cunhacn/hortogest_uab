/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Documentos de venda — Faturas (FT), faturas-recibo (FR), notas de crédito/débito (NC/ND) e recibos (RC/RG). Substitui PRODUCT_SALES do SQLite (cabeçalho/linhas).
/// </summary>
public partial class SalesDocument
{
    /// <summary>
    /// Identificador interno.
    /// </summary>
    public Guid SdcUid { get; set; }

    /// <summary>
    /// Tipo de documento AGT (igual ao da série).
    /// </summary>
    public string SdcDocType { get; set; } = null!;

    /// <summary>
    /// Data do documento (documentDate).
    /// </summary>
    public DateOnly SdcDocumentDate { get; set; }

    /// <summary>
    /// Data/hora de registo e assinatura (systemEntryDate).
    /// </summary>
    public DateTime SdcSystemEntryAt { get; set; }

    /// <summary>
    /// Comprador.
    /// </summary>
    public Guid? SdcBuyUid { get; set; }

    /// <summary>
    /// NIF do adquirente no documento (customerTaxID).
    /// </summary>
    public string SdcCustomerTaxId { get; set; } = null!;

    /// <summary>
    /// País do adquirente (ISO 3166-1 alpha-2).
    /// </summary>
    public string SdcCustomerCountry { get; set; } = null!;

    /// <summary>
    /// Nome do adquirente (companyName).
    /// </summary>
    public string SdcCustomerName { get; set; } = null!;

    /// <summary>
    /// Desembarque de origem do produto.
    /// </summary>
    public Guid? SdcLndUid { get; set; }

    /// <summary>
    /// Pesca de origem (após reconciliação).
    /// </summary>
    public Guid? SdcFisUid { get; set; }

    /// <summary>
    /// CASH (pronto pagamento) ou CREDIT (a crédito).
    /// </summary>
    public string SdcPaymentTerms { get; set; } = null!;

    /// <summary>
    /// Data de vencimento (vendas a crédito).
    /// </summary>
    public DateOnly? SdcDueDate { get; set; }

    /// <summary>
    /// Total sem impostos (netTotal).
    /// </summary>
    public decimal SdcNetTotal { get; set; }

    /// <summary>
    /// Total de impostos (taxPayable).
    /// </summary>
    public decimal SdcTaxPayable { get; set; }

    /// <summary>
    /// Total com impostos (grossTotal).
    /// </summary>
    public decimal SdcGrossTotal { get; set; }

    /// <summary>
    /// Moeda.
    /// </summary>
    public string SdcCurCode { get; set; } = null!;

    /// <summary>
    /// Câmbio (apenas documentos em moeda estrangeira).
    /// </summary>
    public decimal? SdcExchangeRate { get; set; }

    /// <summary>
    /// Documento de origem (obrigatório em NC/ND).
    /// </summary>
    public Guid? SdcReferenceSdcUid { get; set; }

    /// <summary>
    /// Motivo (retificação ou anulação).
    /// </summary>
    public string? SdcReason { get; set; }

    /// <summary>
    /// Utilizador que emitiu.
    /// </summary>
    public Guid SdcOperatorUsrId { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool SdcIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? SdcOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime SdcCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? SdcCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? SdcUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? SdcUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int SdcRowVersion { get; set; }

    public virtual ICollection<AgtSubmissionDocument> AgtSubmissionDocument { get; set; } =
        new List<AgtSubmissionDocument>();

    public virtual ICollection<SalesDocument> InverseSdcReferenceSdcU { get; set; } =
        new List<SalesDocument>();

    public virtual ICollection<Payment> Payment { get; set; } = new List<Payment>();

    public virtual ICollection<PaymentAllocation> PaymentAllocation { get; set; } =
        new List<PaymentAllocation>();

    public virtual ICollection<SalesDocumentLine> SalesDocumentLine { get; set; } =
        new List<SalesDocumentLine>();

    public virtual Buyer? SdcBuyU { get; set; }

    public virtual Currency SdcCurCodeNavigation { get; set; } = null!;

    public virtual Fishing? SdcFisU { get; set; }

    public virtual Landing? SdcLndU { get; set; }

    public virtual AppUser SdcOperatorUsr { get; set; } = null!;

    public virtual Device? SdcOriginDev { get; set; }

    public virtual SalesDocument? SdcReferenceSdcU { get; set; }

    public virtual DocumentCertification? DocumentCertification { get; set; }

    public virtual DocumentCancellation? DocumentCancellation { get; set; }

    public virtual ICollection<PrintRecord> PrintRecord { get; set; } = new List<PrintRecord>();

    /// <summary>Estado derivado (vista fss.vw_sales_document_status, ADR-053).</summary>
    public virtual VwSalesDocumentStatus? StatusView { get; set; }
}
