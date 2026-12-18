/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Estado da embarcação — Estados possíveis por fase de ciclo de vida (na Operação: Operacional, Avariada, Em manutenção, Inoperacional).
/// </summary>
public partial class VesselStatus
{
    /// <summary>
    /// Identificador do estado.
    /// </summary>
    public int VssId { get; set; }

    /// <summary>
    /// Código (OPERATIONAL, BROKEN_DOWN, IN_MAINTENANCE, INOPERATIONAL, ...).
    /// </summary>
    public string VssCode { get; set; } = null!;

    /// <summary>
    /// Designação em português.
    /// </summary>
    public string VssNamePt { get; set; } = null!;

    /// <summary>
    /// Fase do ciclo de vida em que o estado é válido.
    /// </summary>
    public int VssVlcId { get; set; }

    /// <summary>
    /// Se TRUE, a embarcação pode ter pescas planeadas/iniciadas (regra FPL-002).
    /// </summary>
    public bool VssAllowsFishing { get; set; }

    public virtual ICollection<VesselEventsType> VesselEventsType { get; set; } =
        new List<VesselEventsType>();

    public virtual ICollection<VesselStatusChange> VesselStatusChangeVscFromVss { get; set; } =
        new List<VesselStatusChange>();

    public virtual ICollection<VesselStatusChange> VesselStatusChangeVscToVss { get; set; } =
        new List<VesselStatusChange>();

    public virtual VesselLifecycle VssVlc { get; set; } = null!;
}
