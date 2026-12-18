/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Eventos da embarcação — Eventos e atividades na vida da embarcação, planeados ou não, com custo e duração.
/// </summary>
public partial class VesselEvents
{
    /// <summary>
    /// Identificador do evento (pode ser criado offline a bordo).
    /// </summary>
    public Guid VseUid { get; set; }

    /// <summary>
    /// Embarcação.
    /// </summary>
    public int VseVslId { get; set; }

    /// <summary>
    /// Tipo de evento.
    /// </summary>
    public int VseVetId { get; set; }

    /// <summary>
    /// Fase do ciclo de vida em que o evento ocorreu.
    /// </summary>
    public int VseVlcId { get; set; }

    /// <summary>
    /// Descrição resumida.
    /// </summary>
    public string VseDescription { get; set; } = null!;

    /// <summary>
    /// Descrição detalhada.
    /// </summary>
    public string? VseDetailedDescription { get; set; }

    /// <summary>
    /// Se o evento foi planeado.
    /// </summary>
    public bool VseIsPlanned { get; set; }

    /// <summary>
    /// Estado do evento.
    /// </summary>
    public string VseStatus { get; set; } = null!;

    /// <summary>
    /// Início planeado.
    /// </summary>
    public DateTime? VsePlannedStart { get; set; }

    /// <summary>
    /// Fim planeado.
    /// </summary>
    public DateTime? VsePlannedEnd { get; set; }

    /// <summary>
    /// Início efetivo.
    /// </summary>
    public DateTime? VseStartAt { get; set; }

    /// <summary>
    /// Fim efetivo.
    /// </summary>
    public DateTime? VseEndAt { get; set; }

    /// <summary>
    /// Custo do evento.
    /// </summary>
    public decimal VseCostImpact { get; set; }

    /// <summary>
    /// Moeda do custo.
    /// </summary>
    public string? VseCurCode { get; set; }

    /// <summary>
    /// CAPEX (soma ao custo da embarcação) ou OPEX (custo operacional).
    /// </summary>
    public string VseCostClass { get; set; } = null!;

    /// <summary>
    /// Pesca durante a qual ocorreu (ex.: avaria no mar).
    /// </summary>
    public Guid? VseFisUid { get; set; }

    /// <summary>
    /// Latitude da ocorrência.
    /// </summary>
    public decimal? VseLatitude { get; set; }

    /// <summary>
    /// Longitude da ocorrência.
    /// </summary>
    public decimal? VseLongitude { get; set; }

    /// <summary>
    /// Atributos adicionais definidos em EVENTS_TYPE_INFO.
    /// </summary>
    public string? VseExtraData { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool VseIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? VseOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime VseCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? VseCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? VseUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? VseUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int VseRowVersion { get; set; }

    public virtual ICollection<Expense> Expense { get; set; } = new List<Expense>();

    public virtual VesselMaintenanceEvent? VesselMaintenanceEvent { get; set; }

    public virtual ICollection<VesselStatusChange> VesselStatusChange { get; set; } =
        new List<VesselStatusChange>();

    public virtual Currency? VseCurCodeNavigation { get; set; }

    public virtual Fishing? VseFisU { get; set; }

    public virtual Device? VseOriginDev { get; set; }

    public virtual VesselEventsType VseVet { get; set; } = null!;

    public virtual VesselLifecycle VseVlc { get; set; } = null!;

    public virtual Vessel VseVsl { get; set; } = null!;
}
