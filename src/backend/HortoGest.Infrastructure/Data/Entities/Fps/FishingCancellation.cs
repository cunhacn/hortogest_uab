/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Cancelamento da pesca — Cancelamento de uma pesca planeada ou pendente (UC-FPS-12), manual ou pelo agendador (FPL-005).
/// </summary>
public partial class FishingCancellation
{
    /// <summary>
    /// Identificador (UUID v7, pode nascer offline).
    /// </summary>
    public Guid FcnUid { get; set; }

    /// <summary>
    /// Pesca.
    /// </summary>
    public Guid FcnFisUid { get; set; }

    /// <summary>
    /// Motivo do cancelamento.
    /// </summary>
    public string FcnReasonCode { get; set; } = null!;

    /// <summary>
    /// Descrição do cancelamento.
    /// </summary>
    public string? FcnReasonText { get; set; }

    /// <summary>
    /// Data/hora (UTC) do cancelamento.
    /// </summary>
    public DateTime FcnCancelledAt { get; set; }

    /// <summary>
    /// Origem: MANUAL ou SCHEDULER.
    /// </summary>
    public string FcnSource { get; set; } = null!;

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool FcnIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? FcnOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime FcnCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? FcnCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? FcnUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? FcnUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int FcnRowVersion { get; set; }

    public virtual Fishing FcnFisU { get; set; } = null!;

    public virtual Device? FcnOriginDev { get; set; }
}
