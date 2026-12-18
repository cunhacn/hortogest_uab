/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Evento de manutenção — Informação específica de manutenções (extensão 1:1 de VESSEL_EVENTS).
/// </summary>
public partial class VesselMaintenanceEvent
{
    /// <summary>
    /// Identificador da manutenção.
    /// </summary>
    public int VmeId { get; set; }

    /// <summary>
    /// Evento associado.
    /// </summary>
    public Guid VmeVseUid { get; set; }

    /// <summary>
    /// Tipo segundo EN 13306.
    /// </summary>
    public string VmeMaintenanceType { get; set; } = null!;

    /// <summary>
    /// Estaleiro/oficina responsável.
    /// </summary>
    public int? VmeSupplierCpyId { get; set; }

    /// <summary>
    /// Local onde foi realizada.
    /// </summary>
    public int? VmeLocationPorId { get; set; }

    /// <summary>
    /// Número da ordem de trabalho.
    /// </summary>
    public string? VmeWorkOrderNo { get; set; }

    /// <summary>
    /// Horas de motor no momento da manutenção.
    /// </summary>
    public decimal? VmeEngineHours { get; set; }

    /// <summary>
    /// Data prevista da próxima manutenção preventiva.
    /// </summary>
    public DateOnly? VmeNextDueDate { get; set; }

    /// <summary>
    /// Horas de motor previstas para a próxima manutenção.
    /// </summary>
    public decimal? VmeNextDueEngineHours { get; set; }

    /// <summary>
    /// Responsável técnico interno.
    /// </summary>
    public int? VmeResponsibleEmpId { get; set; }

    /// <summary>
    /// Resultado.
    /// </summary>
    public string? VmeResult { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool VmeIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? VmeOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime VmeCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? VmeCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? VmeUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? VmeUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int VmeRowVersion { get; set; }

    public virtual ICollection<VesselMaintenanceEventDetails> VesselMaintenanceEventDetails { get; set; } =
        new List<VesselMaintenanceEventDetails>();

    public virtual Port? VmeLocationPor { get; set; }

    public virtual Device? VmeOriginDev { get; set; }

    public virtual Employee? VmeResponsibleEmp { get; set; }

    public virtual Company? VmeSupplierCpy { get; set; }

    public virtual VesselEvents VmeVseU { get; set; } = null!;
}
