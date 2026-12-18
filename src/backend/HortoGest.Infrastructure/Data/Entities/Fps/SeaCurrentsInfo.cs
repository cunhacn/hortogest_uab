/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Correntes marítimas — Velocidade e direção das correntes e nível do mar por ponto/zona.
/// </summary>
public partial class SeaCurrentsInfo
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public long SciId { get; set; }

    /// <summary>
    /// Zona de pesca.
    /// </summary>
    public int? SciFiaId { get; set; }

    /// <summary>
    /// Latitude.
    /// </summary>
    public decimal SciLatitude { get; set; }

    /// <summary>
    /// Longitude.
    /// </summary>
    public decimal SciLongitude { get; set; }

    /// <summary>
    /// Instante de validade.
    /// </summary>
    public DateTime SciValidAt { get; set; }

    /// <summary>
    /// Instante de emissão.
    /// </summary>
    public DateTime? SciIssuedAt { get; set; }

    /// <summary>
    /// Velocidade da corrente (nós).
    /// </summary>
    public decimal? SciVelocityKn { get; set; }

    /// <summary>
    /// Direção da corrente (graus).
    /// </summary>
    public short? SciDirectionDeg { get; set; }

    /// <summary>
    /// Nível do mar incluindo maré, relativo ao nível médio (m).
    /// </summary>
    public decimal? SciSeaLevelM { get; set; }

    /// <summary>
    /// Fonte dos dados.
    /// </summary>
    public string SciSource { get; set; } = null!;

    public virtual FishingArea? SciFia { get; set; }
}
