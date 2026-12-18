/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Mudança de estado da embarcação — Transições de estado (normalmente despoletadas por um evento: manutenção, avaria).
/// </summary>
public partial class VesselStatusChange
{
    /// <summary>
    /// Identificador da transição.
    /// </summary>
    public long VscId { get; set; }

    /// <summary>
    /// Embarcação.
    /// </summary>
    public int VscVslId { get; set; }

    /// <summary>
    /// Estado anterior.
    /// </summary>
    public int? VscFromVssId { get; set; }

    /// <summary>
    /// Novo estado.
    /// </summary>
    public int VscToVssId { get; set; }

    /// <summary>
    /// Data/hora da transição.
    /// </summary>
    public DateTime VscChangedAt { get; set; }

    /// <summary>
    /// Evento que despoletou a transição.
    /// </summary>
    public Guid? VscVseUid { get; set; }

    /// <summary>
    /// Motivo.
    /// </summary>
    public string? VscReason { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool VscIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? VscOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime VscCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? VscCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? VscUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? VscUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int VscRowVersion { get; set; }

    public virtual VesselStatus? VscFromVss { get; set; }

    public virtual Device? VscOriginDev { get; set; }

    public virtual VesselStatus VscToVss { get; set; } = null!;

    public virtual VesselEvents? VscVseU { get; set; }

    public virtual Vessel VscVsl { get; set; } = null!;
}
