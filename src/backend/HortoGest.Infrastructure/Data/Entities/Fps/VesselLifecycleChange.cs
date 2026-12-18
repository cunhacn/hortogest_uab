/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Mudança de ciclo de vida — Transições entre fases do ciclo de vida (regra FPL-001).
/// </summary>
public partial class VesselLifecycleChange
{
    /// <summary>
    /// Identificador da transição.
    /// </summary>
    public int VlccId { get; set; }

    /// <summary>
    /// Embarcação.
    /// </summary>
    public int VlccVslId { get; set; }

    /// <summary>
    /// Fase anterior.
    /// </summary>
    public int? VlccFromVlcId { get; set; }

    /// <summary>
    /// Nova fase.
    /// </summary>
    public int VlccToVlcId { get; set; }

    /// <summary>
    /// Data/hora da transição.
    /// </summary>
    public DateTime VlccChangedAt { get; set; }

    /// <summary>
    /// Motivo/observações.
    /// </summary>
    public string? VlccReason { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime VlccCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? VlccCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? VlccUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? VlccUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int VlccRowVersion { get; set; }

    public virtual VesselLifecycle? VlccFromVlc { get; set; }

    public virtual VesselLifecycle VlccToVlc { get; set; } = null!;

    public virtual Vessel VlccVsl { get; set; } = null!;
}
