/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Fim da pesca — Finalização da pesca (UC-FPS-11): regresso efetivo, porto de desembarque, gasóleo restante, milhas e horas de motor. Origina o evento fps.fishing.completed.v1.
/// </summary>
public partial class FishingCompletion
{
    /// <summary>
    /// Identificador (UUID v7, pode nascer offline).
    /// </summary>
    public Guid FcmUid { get; set; }

    /// <summary>
    /// Pesca.
    /// </summary>
    public Guid FcmFisUid { get; set; }

    /// <summary>
    /// Regresso efetivo.
    /// </summary>
    public DateTime FcmActualReturnAt { get; set; }

    /// <summary>
    /// Porto de desembarque.
    /// </summary>
    public int FcmLandingPorId { get; set; }

    /// <summary>
    /// Gasóleo restante, em litros.
    /// </summary>
    public decimal? FcmFuelLeftL { get; set; }

    /// <summary>
    /// Milhas náuticas percorridas.
    /// </summary>
    public decimal? FcmMilesNm { get; set; }

    /// <summary>
    /// Contador de horas do motor no regresso.
    /// </summary>
    public decimal? FcmEngineHours { get; set; }

    /// <summary>
    /// Observações.
    /// </summary>
    public string? FcmRemarks { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool FcmIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? FcmOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime FcmCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? FcmCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? FcmUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? FcmUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int FcmRowVersion { get; set; }

    public virtual Fishing FcmFisU { get; set; } = null!;

    public virtual Port FcmLandingPor { get; set; } = null!;

    public virtual Device? FcmOriginDev { get; set; }
}
