/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Posições da embarcação — Trajeto (GPS do tablet ou AIS) com amostragem configurável para poupar dados.
/// </summary>
public partial class VesselPosition
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public long VpoId { get; set; }

    /// <summary>
    /// Embarcação.
    /// </summary>
    public int VpoVslId { get; set; }

    /// <summary>
    /// Pesca em curso.
    /// </summary>
    public Guid? VpoFisUid { get; set; }

    /// <summary>
    /// Instante (UTC).
    /// </summary>
    public DateTime VpoRecordedAt { get; set; }

    /// <summary>
    /// Latitude.
    /// </summary>
    public decimal VpoLatitude { get; set; }

    /// <summary>
    /// Longitude.
    /// </summary>
    public decimal VpoLongitude { get; set; }

    /// <summary>
    /// Velocidade sobre o fundo (nós).
    /// </summary>
    public decimal? VpoSogKn { get; set; }

    /// <summary>
    /// Rumo sobre o fundo (graus).
    /// </summary>
    public decimal? VpoCogDeg { get; set; }

    /// <summary>
    /// Origem.
    /// </summary>
    public string VpoSource { get; set; } = null!;

    /// <summary>
    /// Identificador gerado no dispositivo (idempotência da sincronização).
    /// </summary>
    public Guid? VpoDeviceMutationUid { get; set; }

    public virtual Fishing? VpoFisU { get; set; }

    public virtual Vessel VpoVsl { get; set; } = null!;
}
