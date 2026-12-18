/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Arte de pesca — Tipos de arte de pesca (ex.: rede de cerco com retenida).
/// </summary>
public partial class FishingGearType
{
    /// <summary>
    /// Identificador da arte.
    /// </summary>
    public int FgtId { get; set; }

    /// <summary>
    /// Código ISSCFG Rev.1 (ex.: 01.1).
    /// </summary>
    public string FgtIsscfgCode { get; set; } = null!;

    /// <summary>
    /// Abreviatura padrão (ex.: PS).
    /// </summary>
    public string? FgtAbbrev { get; set; }

    /// <summary>
    /// Designação inglesa oficial.
    /// </summary>
    public string FgtNameEn { get; set; } = null!;

    /// <summary>
    /// Designação portuguesa.
    /// </summary>
    public string FgtNamePt { get; set; } = null!;

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool FgtIsActive { get; set; }

    public virtual ICollection<FishingOperation> FishingOperation { get; set; } =
        new List<FishingOperation>();

    public virtual ICollection<Vessel> Vessel { get; set; } = new List<Vessel>();

    public virtual ICollection<VesselCertificate> VesselCertificate { get; set; } =
        new List<VesselCertificate>();

    public virtual ICollection<VesselEquipment> VesselEquipment { get; set; } =
        new List<VesselEquipment>();
}
