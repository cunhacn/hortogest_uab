/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Partida da pesca — Início da pesca a bordo ou no backoffice (UC-FPS-09): partida efetiva, porto, gasóleo e horas de motor à saída. Uma por pesca.
/// </summary>
public partial class FishingDeparture
{
    /// <summary>
    /// Identificador (UUID v7, pode nascer offline).
    /// </summary>
    public Guid FdpUid { get; set; }

    /// <summary>
    /// Pesca.
    /// </summary>
    public Guid FdpFisUid { get; set; }

    /// <summary>
    /// Partida efetiva.
    /// </summary>
    public DateTime FdpActualDepartureAt { get; set; }

    /// <summary>
    /// Porto de partida efetivo.
    /// </summary>
    public int? FdpDeparturePorId { get; set; }

    /// <summary>
    /// Gasóleo a bordo à partida, em litros.
    /// </summary>
    public decimal? FdpFuelOnBoardL { get; set; }

    /// <summary>
    /// Contador de horas do motor à partida.
    /// </summary>
    public decimal? FdpEngineHours { get; set; }

    /// <summary>
    /// Mestre que iniciou a pesca.
    /// </summary>
    public int? FdpMasterEmpId { get; set; }

    /// <summary>
    /// Observações à partida.
    /// </summary>
    public string? FdpRemarks { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool FdpIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? FdpOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime FdpCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? FdpCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? FdpUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? FdpUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int FdpRowVersion { get; set; }

    public virtual Fishing FdpFisU { get; set; } = null!;

    public virtual Port? FdpDeparturePor { get; set; }

    public virtual Employee? FdpMasterEmp { get; set; }

    public virtual Device? FdpOriginDev { get; set; }

    public virtual ICollection<DepartureAttendance> DepartureAttendance { get; set; } =
        new List<DepartureAttendance>();
}
