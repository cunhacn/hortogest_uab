/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Fps;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Produtos — Artigos vendáveis (espécie × apresentação × unidade de venda, normalmente a caixa). Origem: PRODUCT do SQLite.
/// </summary>
public partial class Product
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int PrdId { get; set; }

    /// <summary>
    /// Código do produto (productCode na fatura eletrónica).
    /// </summary>
    public string PrdCode { get; set; } = null!;

    /// <summary>
    /// Descrição do produto (productDescription).
    /// </summary>
    public string PrdName { get; set; } = null!;

    /// <summary>
    /// Espécie.
    /// </summary>
    public int? PrdFshId { get; set; }

    /// <summary>
    /// Apresentação.
    /// </summary>
    public string PrdPresentation { get; set; } = null!;

    /// <summary>
    /// Unidade de venda (BX caixa, KGM quilograma).
    /// </summary>
    public string PrdUomCode { get; set; } = null!;

    /// <summary>
    /// Peso nominal por unidade de venda (ex.: caixa de 25 kg).
    /// </summary>
    public decimal? PrdNominalWeightKg { get; set; }

    /// <summary>
    /// Taxa de imposto por defeito.
    /// </summary>
    public int PrdTxrId { get; set; }

    /// <summary>
    /// Motivo de isenção por defeito (se isento).
    /// </summary>
    public string? PrdTxeCode { get; set; }

    /// <summary>
    /// Código ISSCFC (opcional, estatística).
    /// </summary>
    public string? PrdIsscfcCode { get; set; }

    /// <summary>
    /// Fotografia do produto (botões do POS).
    /// </summary>
    public Guid? PrdPhotoAttUid { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool PrdIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime PrdCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? PrdCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? PrdUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? PrdUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int PrdRowVersion { get; set; }

    public virtual ICollection<LandingItem> LandingItem { get; set; } = new List<LandingItem>();

    public virtual Fish? PrdFsh { get; set; }

    public virtual Attachment? PrdPhotoAttU { get; set; }

    public virtual TaxExemptionReason? PrdTxeCodeNavigation { get; set; }

    public virtual TaxRate PrdTxr { get; set; } = null!;

    public virtual UnitOfMeasure PrdUomCodeNavigation { get; set; } = null!;

    public virtual ICollection<ProductPrice> ProductPrice { get; set; } = new List<ProductPrice>();

    public virtual ICollection<SalesDocumentLine> SalesDocumentLine { get; set; } =
        new List<SalesDocumentLine>();
}
