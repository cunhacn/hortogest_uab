/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Ems;

/// <summary>
/// Despesas — Despesas da empresa com comprovativo, associação a embarcação/pesca/evento e fluxo de aprovação. Funde BOAT_TRIP_EXPENSES do SQLite.
/// </summary>
public partial class Expense
{
    /// <summary>
    /// Identificador (pode ser registada no telemóvel/tablet).
    /// </summary>
    public Guid ExpUid { get; set; }

    /// <summary>
    /// Código legível (ex.: D-2026-00123).
    /// </summary>
    public string ExpCode { get; set; } = null!;

    /// <summary>
    /// Categoria.
    /// </summary>
    public int ExpExcId { get; set; }

    /// <summary>
    /// Centro de custo.
    /// </summary>
    public int ExpCctId { get; set; }

    /// <summary>
    /// Embarcação.
    /// </summary>
    public int? ExpVslId { get; set; }

    /// <summary>
    /// Pesca.
    /// </summary>
    public Guid? ExpFisUid { get; set; }

    /// <summary>
    /// Evento da embarcação (ex.: manutenção).
    /// </summary>
    public Guid? ExpVseUid { get; set; }

    /// <summary>
    /// Fornecedor.
    /// </summary>
    public int? ExpCsuId { get; set; }

    /// <summary>
    /// Tipo do documento do fornecedor (FT, FR, RC, VD venda a dinheiro, NONE).
    /// </summary>
    public string ExpSupplierDocType { get; set; } = null!;

    /// <summary>
    /// Número do documento do fornecedor.
    /// </summary>
    public string? ExpSupplierDocNo { get; set; }

    /// <summary>
    /// NIF do fornecedor no documento.
    /// </summary>
    public string? ExpSupplierTaxId { get; set; }

    /// <summary>
    /// Data da despesa.
    /// </summary>
    public DateOnly ExpExpenseDate { get; set; }

    /// <summary>
    /// Descrição.
    /// </summary>
    public string ExpDescription { get; set; } = null!;

    /// <summary>
    /// Quantidade (ex.: litros de combustível).
    /// </summary>
    public decimal? ExpQuantity { get; set; }

    /// <summary>
    /// Unidade da quantidade.
    /// </summary>
    public string? ExpUomCode { get; set; }

    /// <summary>
    /// Valor sem IVA.
    /// </summary>
    public decimal ExpNetAmount { get; set; }

    /// <summary>
    /// IVA suportado.
    /// </summary>
    public decimal ExpTaxAmount { get; set; }

    /// <summary>
    /// Valor total.
    /// </summary>
    public decimal ExpGrossAmount { get; set; }

    /// <summary>
    /// Moeda.
    /// </summary>
    public string ExpCurCode { get; set; } = null!;

    /// <summary>
    /// Câmbio para AOA à data da despesa.
    /// </summary>
    public decimal ExpExchangeRate { get; set; }

    /// <summary>
    /// Valor total convertido em AOA (base dos indicadores).
    /// </summary>
    public decimal ExpAmountAoa { get; set; }

    /// <summary>
    /// CAPEX ou OPEX.
    /// </summary>
    public string ExpCostClass { get; set; } = null!;

    /// <summary>
    /// Data-limite de pagamento.
    /// </summary>
    public DateOnly? ExpDueDate { get; set; }

    /// <summary>
    /// Fotografia/PDF do comprovativo.
    /// </summary>
    public Guid? ExpReceiptAttUid { get; set; }

    /// <summary>
    /// Quem submeteu.
    /// </summary>
    public Guid? ExpSubmittedBy { get; set; }

    /// <summary>
    /// Quando foi submetida.
    /// </summary>
    public DateTime? ExpSubmittedAt { get; set; }

    /// <summary>
    /// Despesa recorrente que a originou.
    /// </summary>
    public int? ExpRecurringRexId { get; set; }

    /// <summary>
    /// Licença/certificado que originou a despesa (FPS-RF-007, EMSR-010).
    /// </summary>
    public int? ExpVceId { get; set; }

    /// <summary>
    /// Barco de apoio da pesca cuja componente em dinheiro originou a despesa.
    /// </summary>
    public Guid? ExpFsbUid { get; set; }

    /// <summary>
    /// N.º da submissão (incrementa a cada nova submissão após rejeição) — agrupa as aprovações.
    /// </summary>
    public short ExpSubmissionRound { get; set; }

    /// <summary>
    /// Data/hora (UTC) em que o requerente cancelou a despesa (antes de paga).
    /// </summary>
    public DateTime? ExpCancelledAt { get; set; }

    /// <summary>
    /// Motivo do cancelamento.
    /// </summary>
    public string? ExpCancelReason { get; set; }

    /// <summary>
    /// Origem do registo.
    /// </summary>
    public string ExpOrigin { get; set; } = null!;

    /// <summary>
    /// Observações.
    /// </summary>
    public string? ExpRemarks { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool ExpIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? ExpOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime ExpCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? ExpCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? ExpUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? ExpUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int ExpRowVersion { get; set; }

    public virtual ICollection<CashMovement> CashMovement { get; set; } = new List<CashMovement>();

    public virtual CostCenter ExpCct { get; set; } = null!;

    public virtual CompanySupplier? ExpCsu { get; set; }

    public virtual Currency ExpCurCodeNavigation { get; set; } = null!;

    public virtual ExpenseCategory ExpExc { get; set; } = null!;

    public virtual Fishing? ExpFisU { get; set; }

    public virtual FishingSupportBoats? ExpFsbU { get; set; }

    public virtual Device? ExpOriginDev { get; set; }

    public virtual Attachment? ExpReceiptAttU { get; set; }

    public virtual RecurringExpense? ExpRecurringRex { get; set; }

    public virtual AppUser? ExpSubmittedByNavigation { get; set; }

    public virtual UnitOfMeasure? ExpUomCodeNavigation { get; set; }

    public virtual VesselCertificate? ExpVce { get; set; }

    public virtual VesselEvents? ExpVseU { get; set; }

    public virtual Vessel? ExpVsl { get; set; }

    public virtual ICollection<ExpenseApproval> ExpenseApproval { get; set; } =
        new List<ExpenseApproval>();

    public virtual ICollection<ExpensePayment> ExpensePayment { get; set; } =
        new List<ExpensePayment>();

    public virtual ICollection<PayrollItem> PayrollItem { get; set; } = new List<PayrollItem>();

    public virtual ICollection<VesselMaintenanceEventDetails> VesselMaintenanceEventDetails { get; set; } =
        new List<VesselMaintenanceEventDetails>();

    public virtual SupplierInvoiceCheck? SupplierInvoiceCheck { get; set; }

    /// <summary>Estado derivado (vista ems.vw_expense_status, ADR-053).</summary>
    public virtual VwExpenseStatus? StatusView { get; set; }
}
