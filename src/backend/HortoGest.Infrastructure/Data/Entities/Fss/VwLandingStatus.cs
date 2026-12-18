/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Vista fss.vw_landing_status — Estado do lote derivado do fecho e da reconciliação (ADR-053). Só de leitura.
/// </summary>
public partial class VwLandingStatus
{
    /// <summary>Lote.</summary>
    public Guid LndUid { get; set; }

    /// <summary>OPEN, CLOSED ou RECONCILED.</summary>
    public string Status { get; set; } = null!;

    /// <summary>Fecho em vigor.</summary>
    public DateTime? ClosedAt { get; set; }

    /// <summary>Reconciliação.</summary>
    public DateTime? ReconciledAt { get; set; }
}
