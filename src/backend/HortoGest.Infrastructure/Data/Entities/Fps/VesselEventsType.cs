/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Tipos de eventos — Tipos de eventos (instalação, licenciamento, manutenção, avaria, incidente, inspeção).
/// </summary>
public partial class VesselEventsType
{
    /// <summary>
    /// Identificador do tipo.
    /// </summary>
    public int VetId { get; set; }

    /// <summary>
    /// Designação.
    /// </summary>
    public string VetName { get; set; } = null!;

    /// <summary>
    /// Categoria.
    /// </summary>
    public string VetCategory { get; set; } = null!;

    /// <summary>
    /// Estado que o evento impõe à embarcação ao iniciar (ex.: avaria → Avariada).
    /// </summary>
    public int? VetDefaultVssId { get; set; }

    /// <summary>
    /// Se exige detalhe de manutenção (VESSEL_MAINTENANCE_EVENT).
    /// </summary>
    public bool VetIsMaintenance { get; set; }

    /// <summary>
    /// Classificação de custo por defeito (CAPEX, OPEX, NONE).
    /// </summary>
    public string VetDefaultCostClass { get; set; } = null!;

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool VetIsActive { get; set; }

    public virtual ICollection<EventsTypeInfo> EventsTypeInfo { get; set; } =
        new List<EventsTypeInfo>();

    public virtual ICollection<VesselEvents> VesselEvents { get; set; } = new List<VesselEvents>();

    public virtual VesselStatus? VetDefaultVss { get; set; }
}
