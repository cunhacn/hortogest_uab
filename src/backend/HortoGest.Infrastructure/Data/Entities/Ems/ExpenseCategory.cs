/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Ems;

/// <summary>
/// Categorias de despesa — Categorias de custo mapeadas para contas do Plano Geral de Contabilidade de Angola (classe 7 — custos e perdas por natureza). Funde EXPENSE_TYPE do SQLite.
/// </summary>
public partial class ExpenseCategory
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int ExcId { get; set; }

    /// <summary>
    /// Código interno (ex.: FUEL, MAINT, CREW_SHARE).
    /// </summary>
    public string ExcCode { get; set; } = null!;

    /// <summary>
    /// Designação.
    /// </summary>
    public string ExcName { get; set; } = null!;

    /// <summary>
    /// Categoria-mãe (hierarquia).
    /// </summary>
    public int? ExcParentExcId { get; set; }

    /// <summary>
    /// Conta PGC correspondente (definida pelo contabilista certificado).
    /// </summary>
    public string? ExcPgcAccount { get; set; }

    /// <summary>
    /// CAPEX ou OPEX por defeito.
    /// </summary>
    public string ExcDefaultCostClass { get; set; } = null!;

    /// <summary>
    /// Exige associação a uma embarcação.
    /// </summary>
    public bool ExcRequiresVessel { get; set; }

    /// <summary>
    /// Exige associação a uma pesca (ex.: combustível da viagem).
    /// </summary>
    public bool ExcRequiresFishing { get; set; }

    /// <summary>
    /// Exige comprovativo para submeter (EMSR-001); falso para encargos bancários e remunerações.
    /// </summary>
    public bool ExcRequiresReceipt { get; set; }

    /// <summary>
    /// Conta como custo comum da viagem no cálculo do quinhão (EMSR-007).
    /// </summary>
    public bool ExcIsCommonTripCost { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool ExcIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime ExcCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? ExcCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? ExcUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? ExcUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int ExcRowVersion { get; set; }

    public virtual ICollection<ApprovalRule> ApprovalRule { get; set; } = new List<ApprovalRule>();

    public virtual ICollection<CompanySupplier> CompanySupplier { get; set; } =
        new List<CompanySupplier>();

    public virtual ExpenseCategory? ExcParentExc { get; set; }

    public virtual ICollection<Expense> Expense { get; set; } = new List<Expense>();

    public virtual ICollection<ExpenseCategory> InverseExcParentExc { get; set; } =
        new List<ExpenseCategory>();

    public virtual ICollection<RecurringExpense> RecurringExpense { get; set; } =
        new List<RecurringExpense>();
}
