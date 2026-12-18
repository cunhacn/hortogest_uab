/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Presença à partida — Presença de cada tripulante à partida, incluindo tripulantes de última hora não escalados (FPL-011).
/// </summary>
public partial class DepartureAttendance
{
    /// <summary>
    /// Identificador (UUID v7, pode nascer offline).
    /// </summary>
    public Guid DatUid { get; set; }

    /// <summary>
    /// Partida.
    /// </summary>
    public Guid DatFdpUid { get; set; }

    /// <summary>
    /// Tripulante.
    /// </summary>
    public int DatEmpId { get; set; }

    /// <summary>
    /// Categoria a bordo.
    /// </summary>
    public int DatEjcId { get; set; }

    /// <summary>
    /// Se está a bordo (1) ou faltou (0).
    /// </summary>
    public bool DatPresent { get; set; }

    /// <summary>
    /// Tripulante acrescentado à partida, fora da escala.
    /// </summary>
    public bool DatLastMinute { get; set; }

    /// <summary>
    /// Motivo da falta.
    /// </summary>
    public string? DatAbsenceReason { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool DatIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? DatOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime DatCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? DatCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? DatUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? DatUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int DatRowVersion { get; set; }

    public virtual FishingDeparture DatFdpU { get; set; } = null!;

    public virtual Employee DatEmp { get; set; } = null!;

    public virtual EmployeeJobCategory DatEjc { get; set; } = null!;

    public virtual Device? DatOriginDev { get; set; }
}
