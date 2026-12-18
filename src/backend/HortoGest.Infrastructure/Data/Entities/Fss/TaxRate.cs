/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Taxas de imposto — Taxas de IVA/Imposto de Selo aplicáveis, com tipos e códigos conforme a especificação da faturação eletrónica AGT.
/// </summary>
public partial class TaxRate
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int TxrId { get; set; }

    /// <summary>
    /// Tipo de imposto AGT.
    /// </summary>
    public string TxrTaxType { get; set; } = null!;

    /// <summary>
    /// Código de taxa AGT.
    /// </summary>
    public string TxrTaxCode { get; set; } = null!;

    /// <summary>
    /// Região fiscal (AO ou AO-CAB para Cabinda).
    /// </summary>
    public string TxrRegion { get; set; } = null!;

    /// <summary>
    /// Taxa em percentagem.
    /// </summary>
    public decimal TxrPercentage { get; set; }

    /// <summary>
    /// Início de vigência.
    /// </summary>
    public DateOnly TxrValidFrom { get; set; }

    /// <summary>
    /// Fim de vigência.
    /// </summary>
    public DateOnly? TxrValidTo { get; set; }

    /// <summary>
    /// Descrição (ex.: IVA taxa normal).
    /// </summary>
    public string? TxrDescription { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime TxrCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? TxrCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? TxrUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? TxrUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int TxrRowVersion { get; set; }

    public virtual ICollection<Product> Product { get; set; } = new List<Product>();

    public virtual ICollection<SalesDocumentLine> SalesDocumentLine { get; set; } =
        new List<SalesDocumentLine>();
}
