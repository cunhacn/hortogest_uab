/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Ciclo de vida da embarcação — Fases do ciclo de vida (Desenho, Construção, Operação, Fim de vida), segundo Ang et al. (2017).
/// </summary>
public partial class VesselLifecycle
{
    /// <summary>
    /// Identificador da fase.
    /// </summary>
    public int VlcId { get; set; }

    /// <summary>
    /// Código (DESIGN, CONSTRUCTION, OPERATION, END_OF_LIFE).
    /// </summary>
    public string VlcCode { get; set; } = null!;

    /// <summary>
    /// Designação em português.
    /// </summary>
    public string VlcNamePt { get; set; } = null!;

    /// <summary>
    /// Ordem da fase no ciclo de vida.
    /// </summary>
    public short VlcSeq { get; set; }

    public virtual ICollection<Vessel> Vessel { get; set; } = new List<Vessel>();

    public virtual ICollection<VesselEvents> VesselEvents { get; set; } = new List<VesselEvents>();

    public virtual ICollection<VesselLifecycleChange> VesselLifecycleChangeVlccFromVlc { get; set; } =
        new List<VesselLifecycleChange>();

    public virtual ICollection<VesselLifecycleChange> VesselLifecycleChangeVlccToVlc { get; set; } =
        new List<VesselLifecycleChange>();

    public virtual ICollection<VesselStatus> VesselStatus { get; set; } = new List<VesselStatus>();
}
