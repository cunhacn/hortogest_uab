/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Pesca (plano e viagem) — Plano de pesca e respetiva execução (viagem). Funde BOAT_TRIP do SQLite.
/// </summary>
public partial class Fishing
{
    /// <summary>
    /// Identificador da pesca (UUID v7, pode nascer offline).
    /// </summary>
    public Guid FisUid { get; set; }

    /// <summary>
    /// Código legível (ex.: P-2026-0042).
    /// </summary>
    public string FisCode { get; set; } = null!;

    /// <summary>
    /// Embarcação.
    /// </summary>
    public int FisVslId { get; set; }

    /// <summary>
    /// Partida planeada.
    /// </summary>
    public DateTime FisPlannedDepartureAt { get; set; }

    /// <summary>
    /// Regresso planeado.
    /// </summary>
    public DateTime FisPlannedReturnAt { get; set; }

    /// <summary>
    /// Porto de partida.
    /// </summary>
    public int FisDeparturePorId { get; set; }

    /// <summary>
    /// Zona de pesca planeada.
    /// </summary>
    public int? FisPlannedFiaId { get; set; }

    /// <summary>
    /// Espécie-alvo.
    /// </summary>
    public int? FisTargetFshId { get; set; }

    /// <summary>
    /// Mestre/arrais responsável (CaptainID no SQLite).
    /// </summary>
    public int? FisMasterEmpId { get; set; }

    /// <summary>
    /// Gestor de frota que autorizou a partida com risco vermelho (FPL-015).
    /// </summary>
    public Guid? FisRedRiskAuthBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da autorização com risco vermelho.
    /// </summary>
    public DateTime? FisRedRiskAuthAt { get; set; }

    /// <summary>
    /// Justificação da autorização com risco vermelho.
    /// </summary>
    public string? FisRedRiskAuthReason { get; set; }

    /// <summary>
    /// Observações.
    /// </summary>
    public string? FisRemarks { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool FisIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? FisOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime FisCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? FisCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? FisUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? FisUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int FisRowVersion { get; set; }

    public virtual ICollection<Expense> Expense { get; set; } = new List<Expense>();

    public virtual Port FisDeparturePor { get; set; } = null!;

    public virtual Employee? FisMasterEmp { get; set; }

    public virtual Device? FisOriginDev { get; set; }

    public virtual FishingArea? FisPlannedFia { get; set; }

    public virtual Fish? FisTargetFsh { get; set; }

    public virtual Vessel FisVsl { get; set; } = null!;

    public virtual ICollection<FishingCrew> FishingCrew { get; set; } = new List<FishingCrew>();

    public virtual ICollection<FishingDetails> FishingDetails { get; set; } =
        new List<FishingDetails>();

    public virtual ICollection<FishingOperation> FishingOperation { get; set; } =
        new List<FishingOperation>();

    public virtual ICollection<FishingProductionAllocations> FishingProductionAllocations { get; set; } =
        new List<FishingProductionAllocations>();

    public virtual ICollection<FishingSupportBoats> FishingSupportBoats { get; set; } =
        new List<FishingSupportBoats>();

    public virtual ICollection<FishingTanksVolumes> FishingTanksVolumes { get; set; } =
        new List<FishingTanksVolumes>();

    public virtual ICollection<FishingVisitor> FishingVisitor { get; set; } =
        new List<FishingVisitor>();

    public virtual ICollection<Landing> Landing { get; set; } = new List<Landing>();

    public virtual ICollection<PayrollRun> PayrollRun { get; set; } = new List<PayrollRun>();

    public virtual ICollection<SalesDocument> SalesDocument { get; set; } =
        new List<SalesDocument>();

    public virtual ICollection<VesselEvents> VesselEvents { get; set; } = new List<VesselEvents>();

    public virtual ICollection<VesselPosition> VesselPosition { get; set; } =
        new List<VesselPosition>();

    public virtual FishingDeparture? FishingDeparture { get; set; }

    public virtual FishingCompletion? FishingCompletion { get; set; }

    public virtual FishingCancellation? FishingCancellation { get; set; }

    /// <summary>Estado derivado (vista fps.vw_fishing_status, ADR-053).</summary>
    public virtual VwFishingStatus? StatusView { get; set; }
}
