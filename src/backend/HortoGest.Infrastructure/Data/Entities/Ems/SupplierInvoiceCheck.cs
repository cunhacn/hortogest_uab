/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Ems;

/// <summary>
/// Validação da fatura do fornecedor — Validação na AGT da fatura eletrónica do fornecedor associada a uma despesa (UC-EMS-10) e percentagem de IVA dedutível.
/// </summary>
public partial class SupplierInvoiceCheck
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int SicId { get; set; }

    /// <summary>
    /// Despesa.
    /// </summary>
    public Guid SicExpUid { get; set; }

    /// <summary>
    /// Resultado da validação.
    /// </summary>
    public string SicResult { get; set; } = null!;

    /// <summary>
    /// Data/hora (UTC) da validação.
    /// </summary>
    public DateTime SicValidatedAt { get; set; }

    /// <summary>
    /// Percentagem de IVA dedutível.
    /// </summary>
    public decimal SicDeductibleTaxPct { get; set; }

    /// <summary>
    /// Resposta da AGT.
    /// </summary>
    public string? SicResponse { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime SicCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? SicCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? SicUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? SicUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int SicRowVersion { get; set; }

    public virtual Expense SicExpU { get; set; } = null!;
}
