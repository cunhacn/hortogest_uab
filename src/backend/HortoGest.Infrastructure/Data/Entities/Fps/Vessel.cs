/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Emd;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Embarcação — Dados de registo, dimensões, capacidade e custo da embarcação. Chave substituta VSL_ID (o número IMO é opcional para navios de pesca &lt; 100 GT e passa a atributo único).
/// </summary>
public partial class Vessel
{
    /// <summary>
    /// Identificador interno da embarcação.
    /// </summary>
    public int VslId { get; set; }

    /// <summary>
    /// Número IMO (7 dígitos com dígito de controlo). Opcional para embarcações não abrangidas.
    /// </summary>
    public string? VslImoNo { get; set; }

    /// <summary>
    /// Nome da embarcação.
    /// </summary>
    public string VslName { get; set; } = null!;

    /// <summary>
    /// Matrícula nacional atribuída pela autoridade marítima.
    /// </summary>
    public string VslRegistrationNo { get; set; } = null!;

    /// <summary>
    /// Porto de registo.
    /// </summary>
    public int? VslRegistryPorId { get; set; }

    /// <summary>
    /// Bandeira (país de registo).
    /// </summary>
    public string VslFlagCtrCode { get; set; } = null!;

    /// <summary>
    /// Indicativo internacional de chamada rádio (IRCS).
    /// </summary>
    public string? VslCallsign { get; set; }

    /// <summary>
    /// Maritime Mobile Service Identity (9 dígitos; os 3 primeiros = MID do país).
    /// </summary>
    public string? VslMmsi { get; set; }

    /// <summary>
    /// Tipo de embarcação (ISSCFV).
    /// </summary>
    public int VslVstId { get; set; }

    /// <summary>
    /// Arte de pesca principal (ISSCFG).
    /// </summary>
    public int? VslMainFgtId { get; set; }

    /// <summary>
    /// Material do casco (STEEL, WOOD, FIBREGLASS, ALUMINIUM, OTHER).
    /// </summary>
    public string? VslHullMaterial { get; set; }

    /// <summary>
    /// Comprimento fora a fora (LOA) em metros.
    /// </summary>
    public decimal VslLengthOverallM { get; set; }

    /// <summary>
    /// Boca (largura máxima) em metros.
    /// </summary>
    public decimal VslBreadthM { get; set; }

    /// <summary>
    /// Pontal em metros.
    /// </summary>
    public decimal? VslDepthM { get; set; }

    /// <summary>
    /// Arqueação bruta (GT).
    /// </summary>
    public decimal? VslGrossTonnage { get; set; }

    /// <summary>
    /// Arqueação líquida (NT).
    /// </summary>
    public decimal? VslNetTonnage { get; set; }

    /// <summary>
    /// Porte bruto em toneladas.
    /// </summary>
    public decimal? VslDeadweightT { get; set; }

    /// <summary>
    /// Ano de construção (1900 até ao ano corrente; limite superior validado na aplicação).
    /// </summary>
    public short? VslYearBuilt { get; set; }

    /// <summary>
    /// Estaleiro construtor.
    /// </summary>
    public string? VslBuilderName { get; set; }

    /// <summary>
    /// Tipo de motor principal.
    /// </summary>
    public int VslVenId { get; set; }

    /// <summary>
    /// Potência do motor principal em kW.
    /// </summary>
    public decimal? VslEnginePowerKw { get; set; }

    /// <summary>
    /// Capacidade total dos porões de peixe em m³ (soma dos tanques).
    /// </summary>
    public decimal? VslFishHoldCapacityM3 { get; set; }

    /// <summary>
    /// Lotação máxima de pessoas a bordo (tripulação + visitantes).
    /// </summary>
    public short? VslCrewCapacity { get; set; }

    /// <summary>
    /// Proprietário registado.
    /// </summary>
    public int VslCowId { get; set; }

    /// <summary>
    /// Operador atual.
    /// </summary>
    public int? VslCopId { get; set; }

    /// <summary>
    /// Custo total acumulado (aquisição/construção + eventos CAPEX).
    /// </summary>
    public decimal VslTotalCost { get; set; }

    /// <summary>
    /// Moeda do custo total.
    /// </summary>
    public string VslCostCurCode { get; set; } = null!;

    /// <summary>
    /// Fase atual do ciclo de vida.
    /// </summary>
    public int VslVlcId { get; set; }

    /// <summary>
    /// Fotografia principal (anexo).
    /// </summary>
    public Guid? VslPhotoAttUid { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool VslIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime VslCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? VslCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? VslUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? VslUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int VslRowVersion { get; set; }

    public virtual CostCenter? CostCenter { get; set; }

    public virtual ICollection<Device> Device { get; set; } = new List<Device>();

    public virtual ICollection<Expense> Expense { get; set; } = new List<Expense>();

    public virtual ICollection<Fishing> Fishing { get; set; } = new List<Fishing>();

    public virtual ICollection<KpiSnapshot> KpiSnapshot { get; set; } = new List<KpiSnapshot>();

    public virtual ICollection<KpiTarget> KpiTarget { get; set; } = new List<KpiTarget>();

    public virtual ICollection<Landing> Landing { get; set; } = new List<Landing>();

    public virtual ICollection<ProfitDistribution> ProfitDistribution { get; set; } =
        new List<ProfitDistribution>();

    public virtual ICollection<RecurringExpense> RecurringExpense { get; set; } =
        new List<RecurringExpense>();

    public virtual ICollection<UserRole> UserRole { get; set; } = new List<UserRole>();

    public virtual ICollection<VesselCertificate> VesselCertificate { get; set; } =
        new List<VesselCertificate>();

    public virtual ICollection<VesselEquipment> VesselEquipment { get; set; } =
        new List<VesselEquipment>();

    public virtual ICollection<VesselEvents> VesselEvents { get; set; } = new List<VesselEvents>();

    public virtual ICollection<VesselLifecycleChange> VesselLifecycleChange { get; set; } =
        new List<VesselLifecycleChange>();

    public virtual ICollection<VesselPartners> VesselPartners { get; set; } =
        new List<VesselPartners>();

    public virtual ICollection<VesselPartnersHistory> VesselPartnersHistory { get; set; } =
        new List<VesselPartnersHistory>();

    public virtual ICollection<VesselPosition> VesselPosition { get; set; } =
        new List<VesselPosition>();

    public virtual ICollection<VesselStatusChange> VesselStatusChange { get; set; } =
        new List<VesselStatusChange>();

    public virtual ICollection<VesselTanksDetails> VesselTanksDetails { get; set; } =
        new List<VesselTanksDetails>();

    public virtual CompanyOperator? VslCop { get; set; }

    public virtual Currency VslCostCurCodeNavigation { get; set; } = null!;

    public virtual CompanyOwner VslCow { get; set; } = null!;

    public virtual Country VslFlagCtrCodeNavigation { get; set; } = null!;

    public virtual FishingGearType? VslMainFgt { get; set; }

    public virtual Attachment? VslPhotoAttU { get; set; }

    public virtual Port? VslRegistryPor { get; set; }

    public virtual VesselEngineType VslVen { get; set; } = null!;

    public virtual VesselLifecycle VslVlc { get; set; } = null!;

    public virtual VesselType VslVst { get; set; } = null!;

    /// <summary>Estado derivado (vista fps.vw_vessel_status, ADR-053).</summary>
    public virtual VwVesselStatus? StatusView { get; set; }
}
