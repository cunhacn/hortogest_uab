/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Tipo de embarcação — Classificação do tipo de embarcação de pesca (ex.: cercador com retenida).
/// </summary>
public partial class VesselType
{
    /// <summary>
    /// Identificador do tipo.
    /// </summary>
    public int VstId { get; set; }

    /// <summary>
    /// Designação em português.
    /// </summary>
    public string VstName { get; set; } = null!;

    /// <summary>
    /// Código ISSCFV (FAO CWP).
    /// </summary>
    public string? VstIsscfvCode { get; set; }

    /// <summary>
    /// Abreviatura padrão ISSCFV.
    /// </summary>
    public string? VstIsscfvAbbrev { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool VstIsActive { get; set; }

    public virtual ICollection<Vessel> Vessel { get; set; } = new List<Vessel>();
}
