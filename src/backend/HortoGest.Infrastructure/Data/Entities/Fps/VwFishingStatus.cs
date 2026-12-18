/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Vista fps.vw_fishing_status — Estado da pesca derivado dos factos (ADR-053): plano, partida, fim, cancelamento e disponibilidade da embarcação. Só de leitura.
/// </summary>
public partial class VwFishingStatus
{
    /// <summary>Pesca.</summary>
    public Guid FisUid { get; set; }

    /// <summary>Embarcação.</summary>
    public int FisVslId { get; set; }

    /// <summary>PLANNED, PENDING, IN_PROGRESS, COMPLETED ou CANCELLED.</summary>
    public string Status { get; set; } = null!;

    /// <summary>Partida efetiva (FISHING_DEPARTURE).</summary>
    public DateTime? ActualDepartureAt { get; set; }

    /// <summary>Regresso efetivo (FISHING_COMPLETION).</summary>
    public DateTime? ActualReturnAt { get; set; }

    /// <summary>Porto de desembarque.</summary>
    public int? LandingPorId { get; set; }

    /// <summary>Motivo do cancelamento.</summary>
    public string? CancelReasonCode { get; set; }

    /// <summary>Descrição do cancelamento.</summary>
    public string? CancelReasonText { get; set; }

    /// <summary>Data do cancelamento.</summary>
    public DateTime? CancelledAt { get; set; }

    /// <summary>Motivo da pesca estar pendente (embarcação indisponível).</summary>
    public string? PendingReason { get; set; }
}
