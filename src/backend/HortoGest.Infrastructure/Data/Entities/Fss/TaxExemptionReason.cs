/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Motivos de isenção — Códigos de motivo de isenção de IVA a indicar nas linhas isentas (lista oficial AGT a carregar).
/// </summary>
public partial class TaxExemptionReason
{
    /// <summary>
    /// Código AGT do motivo de isenção.
    /// </summary>
    public string TxeCode { get; set; } = null!;

    /// <summary>
    /// Descrição.
    /// </summary>
    public string TxeDescription { get; set; } = null!;

    /// <summary>
    /// Norma legal aplicável.
    /// </summary>
    public string? TxeLegalBasis { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool TxeIsActive { get; set; }

    public virtual ICollection<Product> Product { get; set; } = new List<Product>();

    public virtual ICollection<SalesDocumentLine> SalesDocumentLine { get; set; } =
        new List<SalesDocumentLine>();
}
