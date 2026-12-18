/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Detalhes dos tanques — Tanques/porões da embarcação, dimensões e tipo de conservação.
/// </summary>
public partial class VesselTanksDetails
{
    /// <summary>
    /// Identificador do tanque.
    /// </summary>
    public int VtdId { get; set; }

    /// <summary>
    /// Embarcação.
    /// </summary>
    public int VtdVslId { get; set; }

    /// <summary>
    /// Designação (ex.: Porão 1 BB).
    /// </summary>
    public string VtdName { get; set; } = null!;

    /// <summary>
    /// Tipo de tanque.
    /// </summary>
    public string VtdTankType { get; set; } = null!;

    /// <summary>
    /// Conservação: NONE, ICE (gelo), RSW (água do mar refrigerada), CSW (água do mar arrefecida), FREEZER.
    /// </summary>
    public string VtdPreservation { get; set; } = null!;

    /// <summary>
    /// Comprimento em metros.
    /// </summary>
    public decimal? VtdLengthM { get; set; }

    /// <summary>
    /// Largura em metros.
    /// </summary>
    public decimal? VtdWidthM { get; set; }

    /// <summary>
    /// Altura em metros.
    /// </summary>
    public decimal? VtdHeightM { get; set; }

    /// <summary>
    /// Volume útil em m³ (medido ou calculado).
    /// </summary>
    public decimal VtdVolumeM3 { get; set; }

    /// <summary>
    /// Fator de conversão volume→peso usado na estimativa de produção (específico do tanque e conservação).
    /// </summary>
    public decimal? VtdKgPerM3 { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool VtdIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime VtdCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? VtdCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? VtdUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? VtdUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int VtdRowVersion { get; set; }

    public virtual ICollection<FishingTanksVolumes> FishingTanksVolumes { get; set; } =
        new List<FishingTanksVolumes>();

    public virtual Vessel VtdVsl { get; set; } = null!;
}
