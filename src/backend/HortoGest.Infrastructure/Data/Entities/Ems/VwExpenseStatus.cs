/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Ems;

/// <summary>
/// Vista ems.vw_expense_status — Estado da despesa derivado da aprovação, do pagamento e da validação AGT (ADR-053). Só de leitura.
/// </summary>
public partial class VwExpenseStatus
{
    /// <summary>Despesa.</summary>
    public Guid ExpUid { get; set; }

    /// <summary>DRAFT, SUBMITTED, APPROVED, REJECTED, PAID ou CANCELLED.</summary>
    public string Status { get; set; } = null!;

    /// <summary>Último nível aprovado na ronda.</summary>
    public int ApprovalLevelDone { get; set; }

    /// <summary>Quem tomou a decisão final.</summary>
    public Guid? DecidedBy { get; set; }

    /// <summary>Quando.</summary>
    public DateTime? DecidedAt { get; set; }

    /// <summary>Motivo da rejeição.</summary>
    public string? RejectionReason { get; set; }

    /// <summary>Valor pago.</summary>
    public decimal PaidAmount { get; set; }

    /// <summary>Resultado da validação AGT.</summary>
    public string? AgtResult { get; set; }

    /// <summary>IVA dedutível (%).</summary>
    public decimal? DeductibleTaxPct { get; set; }

    /// <summary>Data da validação AGT.</summary>
    public DateTime? AgtValidatedAt { get; set; }
}
