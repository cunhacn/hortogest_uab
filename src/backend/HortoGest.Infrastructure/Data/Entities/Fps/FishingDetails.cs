/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Detalhes da pesca (diário de bordo) — Leituras operacionais ao longo da viagem: partida, lances, regresso — combustível, horas de motor, milhas, posição.
/// </summary>
public partial class FishingDetails
{
    /// <summary>
    /// Identificador da leitura.
    /// </summary>
    public Guid FsdUid { get; set; }

    /// <summary>
    /// Pesca.
    /// </summary>
    public Guid FsdFisUid { get; set; }

    /// <summary>
    /// Instante da leitura.
    /// </summary>
    public DateTime FsdRecordedAt { get; set; }

    /// <summary>
    /// Fase (DEPARTURE, AT_SEA, ARRIVAL, LANDING).
    /// </summary>
    public string FsdPhase { get; set; } = null!;

    /// <summary>
    /// Latitude.
    /// </summary>
    public decimal? FsdLatitude { get; set; }

    /// <summary>
    /// Longitude.
    /// </summary>
    public decimal? FsdLongitude { get; set; }

    /// <summary>
    /// Nível de combustível (litros).
    /// </summary>
    public decimal? FsdFuelLevelL { get; set; }

    /// <summary>
    /// Contador de horas do motor.
    /// </summary>
    public decimal? FsdEngineHours { get; set; }

    /// <summary>
    /// Odómetro/milhas percorridas acumuladas (NM).
    /// </summary>
    public decimal? FsdLogNm { get; set; }

    /// <summary>
    /// Vento observado (Beaufort).
    /// </summary>
    public short? FsdObsBeaufort { get; set; }

    /// <summary>
    /// Estado do mar observado (escala de Douglas 0-9).
    /// </summary>
    public short? FsdObsSeaState { get; set; }

    /// <summary>
    /// Observações.
    /// </summary>
    public string? FsdRemarks { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool FsdIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? FsdOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime FsdCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? FsdCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? FsdUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? FsdUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int FsdRowVersion { get; set; }

    public virtual Fishing FsdFisU { get; set; } = null!;

    public virtual Device? FsdOriginDev { get; set; }
}
