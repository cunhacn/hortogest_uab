/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Fss;

namespace HortoGest.Infrastructure.Data.Entities.Plt;

/// <summary>
/// Dispositivos — Dispositivos móveis registados (tablets de bordo, POS Sunmi, telemóveis) — requisito do Administrador.
/// </summary>
public partial class Device
{
    /// <summary>
    /// Identificador do dispositivo (gerado no registo).
    /// </summary>
    public Guid DevId { get; set; }

    /// <summary>
    /// Nome (ex.: POS-DOCA-01, TAB-HORTOMAR-I).
    /// </summary>
    public string DevName { get; set; } = null!;

    /// <summary>
    /// Tipo.
    /// </summary>
    public string DevDeviceType { get; set; } = null!;

    /// <summary>
    /// Modelo (ex.: Sunmi V2 PRO).
    /// </summary>
    public string? DevModel { get; set; }

    /// <summary>
    /// Número de série.
    /// </summary>
    public string? DevSerialNo { get; set; }

    /// <summary>
    /// Embarcação a que o tablet está afeto.
    /// </summary>
    public int? DevAssignedVslId { get; set; }

    /// <summary>
    /// Chave pública do dispositivo (autenticação do dispositivo e assinatura dos lotes de sincronização).
    /// </summary>
    public string? DevPublicKeyPem { get; set; }

    /// <summary>
    /// Token de notificações push.
    /// </summary>
    public string? DevPushToken { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool DevIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime DevCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? DevCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? DevUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? DevUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int DevRowVersion { get; set; }

    public virtual ICollection<Attachment> Attachment { get; set; } = new List<Attachment>();

    public virtual ICollection<Buyer> Buyer { get; set; } = new List<Buyer>();

    public virtual ICollection<CashMovement> CashMovement { get; set; } = new List<CashMovement>();

    public virtual ICollection<CashSession> CashSessionCssDev { get; set; } =
        new List<CashSession>();

    public virtual ICollection<CashSession> CashSessionCssOriginDev { get; set; } =
        new List<CashSession>();

    public virtual Vessel? DevAssignedVsl { get; set; }

    public virtual ICollection<EmployeeAbsence> EmployeeAbsence { get; set; } =
        new List<EmployeeAbsence>();

    public virtual ICollection<EmployeeAdvance> EmployeeAdvance { get; set; } =
        new List<EmployeeAdvance>();

    public virtual ICollection<Expense> Expense { get; set; } = new List<Expense>();

    public virtual ICollection<ExpensePayment> ExpensePayment { get; set; } =
        new List<ExpensePayment>();

    public virtual ICollection<Fishing> Fishing { get; set; } = new List<Fishing>();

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

    public virtual ICollection<InvoiceSeries> InvoiceSeries { get; set; } =
        new List<InvoiceSeries>();

    public virtual ICollection<Landing> Landing { get; set; } = new List<Landing>();

    public virtual ICollection<LandingItem> LandingItem { get; set; } = new List<LandingItem>();

    public virtual ICollection<Payment> Payment { get; set; } = new List<Payment>();

    public virtual ICollection<PaymentAllocation> PaymentAllocation { get; set; } =
        new List<PaymentAllocation>();

    public virtual ICollection<ProductPrice> ProductPrice { get; set; } = new List<ProductPrice>();

    public virtual ICollection<SalesDocument> SalesDocument { get; set; } =
        new List<SalesDocument>();

    public virtual ICollection<SalesDocumentLine> SalesDocumentLine { get; set; } =
        new List<SalesDocumentLine>();

    public virtual ICollection<SyncCheckpoint> SyncCheckpoint { get; set; } =
        new List<SyncCheckpoint>();

    public virtual ICollection<SyncInbox> SyncInbox { get; set; } = new List<SyncInbox>();

    public virtual ICollection<VesselEvents> VesselEvents { get; set; } = new List<VesselEvents>();

    public virtual ICollection<VesselMaintenanceEvent> VesselMaintenanceEvent { get; set; } =
        new List<VesselMaintenanceEvent>();

    public virtual ICollection<VesselMaintenanceEventDetails> VesselMaintenanceEventDetails { get; set; } =
        new List<VesselMaintenanceEventDetails>();

    public virtual ICollection<VesselStatusChange> VesselStatusChange { get; set; } =
        new List<VesselStatusChange>();

    public virtual ICollection<DeviceApproval> DeviceApproval { get; set; } =
        new List<DeviceApproval>();

    /// <summary>Estado derivado (vista plt.vw_device_status, ADR-053).</summary>
    public virtual VwDeviceStatus? StatusView { get; set; }
}
