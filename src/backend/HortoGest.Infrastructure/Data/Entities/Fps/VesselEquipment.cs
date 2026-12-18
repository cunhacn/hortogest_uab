/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Equipamento — Equipamentos instalados na embarcação.
/// </summary>
public partial class VesselEquipment
{
    /// <summary>
    /// Identificador do equipamento.
    /// </summary>
    public int VeqId { get; set; }

    /// <summary>
    /// Embarcação onde está instalado.
    /// </summary>
    public int VeqVslId { get; set; }

    /// <summary>
    /// Tipo de equipamento.
    /// </summary>
    public int VeqVqtId { get; set; }

    /// <summary>
    /// Arte de pesca (se o equipamento for uma rede/arte).
    /// </summary>
    public int? VeqFgtId { get; set; }

    /// <summary>
    /// Designação do equipamento.
    /// </summary>
    public string VeqName { get; set; } = null!;

    /// <summary>
    /// Fabricante.
    /// </summary>
    public string? VeqManufacturer { get; set; }

    /// <summary>
    /// Modelo.
    /// </summary>
    public string? VeqModel { get; set; }

    /// <summary>
    /// Número de série.
    /// </summary>
    public string? VeqSerialNo { get; set; }

    /// <summary>
    /// Data de instalação.
    /// </summary>
    public DateOnly? VeqInstallDate { get; set; }

    /// <summary>
    /// Custo de aquisição e instalação.
    /// </summary>
    public decimal VeqTotalCost { get; set; }

    /// <summary>
    /// Moeda do custo.
    /// </summary>
    public string? VeqCurCode { get; set; }

    /// <summary>
    /// Estado (substitui os códigos 0,1,3,4 do relatório).
    /// </summary>
    public string VeqStatus { get; set; } = null!;

    /// <summary>
    /// Próxima inspeção obrigatória.
    /// </summary>
    public DateOnly? VeqNextInspectionDate { get; set; }

    /// <summary>
    /// Observações.
    /// </summary>
    public string? VeqRemarks { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool VeqIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime VeqCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? VeqCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? VeqUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? VeqUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int VeqRowVersion { get; set; }

    public virtual Currency? VeqCurCodeNavigation { get; set; }

    public virtual FishingGearType? VeqFgt { get; set; }

    public virtual VesselEquipmentType VeqVqt { get; set; } = null!;

    public virtual Vessel VeqVsl { get; set; } = null!;

    public virtual ICollection<VesselMaintenanceEventDetails> VesselMaintenanceEventDetails { get; set; } =
        new List<VesselMaintenanceEventDetails>();
}
