/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;

namespace HortoGest.Infrastructure.Data.Entities.Ems;

/// <summary>
/// Fornecedores — Especialização de Empresas: fornecedores de bens e serviços (combustível, gelo, estaleiros, peças). Funde SELLER do SQLite.
/// </summary>
public partial class CompanySupplier
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int CsuId { get; set; }

    /// <summary>
    /// Entidade.
    /// </summary>
    public int CsuCpyId { get; set; }

    /// <summary>
    /// Categoria de despesa habitual.
    /// </summary>
    public int? CsuDefaultExcId { get; set; }

    /// <summary>
    /// Prazo de pagamento acordado (dias).
    /// </summary>
    public short CsuPaymentTermDays { get; set; }

    /// <summary>
    /// Conta bancária para pagamentos.
    /// </summary>
    public int? CsuDefaultBkaId { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool CsuIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime CsuCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? CsuCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? CsuUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? CsuUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int CsuRowVersion { get; set; }

    public virtual Company CsuCpy { get; set; } = null!;

    public virtual BankAccount? CsuDefaultBka { get; set; }

    public virtual ExpenseCategory? CsuDefaultExc { get; set; }

    public virtual ICollection<Expense> Expense { get; set; } = new List<Expense>();

    public virtual ICollection<RecurringExpense> RecurringExpense { get; set; } =
        new List<RecurringExpense>();
}
