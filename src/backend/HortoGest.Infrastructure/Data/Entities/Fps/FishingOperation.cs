/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Lance de pesca — Cada lance (largada e alagem da rede) com posição, arte e captura estimada.
/// </summary>
public partial class FishingOperation
{
    /// <summary>
    /// Identificador do lance.
    /// </summary>
    public Guid FopUid { get; set; }

    /// <summary>
    /// Pesca.
    /// </summary>
    public Guid FopFisUid { get; set; }

    /// <summary>
    /// Número sequencial do lance na viagem.
    /// </summary>
    public short FopSeqNo { get; set; }

    /// <summary>
    /// Arte usada.
    /// </summary>
    public int FopFgtId { get; set; }

    /// <summary>
    /// Zona de pesca.
    /// </summary>
    public int? FopFiaId { get; set; }

    /// <summary>
    /// Início do lance.
    /// </summary>
    public DateTime FopStartAt { get; set; }

    /// <summary>
    /// Fim do lance.
    /// </summary>
    public DateTime? FopEndAt { get; set; }

    /// <summary>
    /// Latitude no início.
    /// </summary>
    public decimal? FopStartLat { get; set; }

    /// <summary>
    /// Longitude no início.
    /// </summary>
    public decimal? FopStartLon { get; set; }

    /// <summary>
    /// Espécie predominante.
    /// </summary>
    public int? FopMainFshId { get; set; }

    /// <summary>
    /// Captura estimada (kg).
    /// </summary>
    public decimal FopEstimatedCatchKg { get; set; }

    /// <summary>
    /// Resultado do lance.
    /// </summary>
    public string FopResult { get; set; } = null!;

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool FopIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? FopOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime FopCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? FopCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? FopUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? FopUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int FopRowVersion { get; set; }

    public virtual FishingGearType FopFgt { get; set; } = null!;

    public virtual FishingArea? FopFia { get; set; }

    public virtual Fishing FopFisU { get; set; } = null!;

    public virtual Fish? FopMainFsh { get; set; }

    public virtual Device? FopOriginDev { get; set; }
}
