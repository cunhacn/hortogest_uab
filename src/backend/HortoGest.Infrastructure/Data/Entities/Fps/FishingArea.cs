/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Zonas de pesca — Zonas onde a pesca é efetuada, com geometria e profundidade.
/// </summary>
public partial class FishingArea
{
    /// <summary>
    /// Identificador da zona.
    /// </summary>
    public int FiaId { get; set; }

    /// <summary>
    /// Designação local da zona.
    /// </summary>
    public string FiaName { get; set; } = null!;

    /// <summary>
    /// Área/subárea FAO (ex.: 47).
    /// </summary>
    public string FiaFaoAreaCode { get; set; } = null!;

    /// <summary>
    /// Latitude do centroide.
    /// </summary>
    public decimal FiaCenterLat { get; set; }

    /// <summary>
    /// Longitude do centroide.
    /// </summary>
    public decimal FiaCenterLon { get; set; }

    /// <summary>
    /// Polígono GeoJSON (RFC 7946) da zona.
    /// </summary>
    public string? FiaGeometry { get; set; }

    /// <summary>
    /// Profundidade mínima (m).
    /// </summary>
    public decimal? FiaDepthMinM { get; set; }

    /// <summary>
    /// Profundidade máxima (m).
    /// </summary>
    public decimal? FiaDepthMaxM { get; set; }

    /// <summary>
    /// Porto de referência.
    /// </summary>
    public int? FiaBasePorId { get; set; }

    /// <summary>
    /// Distância ao porto de referência em milhas náuticas.
    /// </summary>
    public decimal? FiaDistanceFromPortNm { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool FiaIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime FiaCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? FiaCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? FiaUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? FiaUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int FiaRowVersion { get; set; }

    public virtual ICollection<ClimateInfo> ClimateInfo { get; set; } = new List<ClimateInfo>();

    public virtual Port? FiaBasePor { get; set; }

    public virtual ICollection<Fishing> Fishing { get; set; } = new List<Fishing>();

    public virtual ICollection<FishingOperation> FishingOperation { get; set; } =
        new List<FishingOperation>();

    public virtual ICollection<SeaCurrentsInfo> SeaCurrentsInfo { get; set; } =
        new List<SeaCurrentsInfo>();
}
