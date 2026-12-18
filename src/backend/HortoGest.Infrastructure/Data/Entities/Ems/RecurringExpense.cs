/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Fps;

namespace HortoGest.Infrastructure.Data.Entities.Ems;

/// <summary>
/// Despesas recorrentes — Modelos de despesas periódicas (rendas, seguros, comunicações) que geram rascunhos automaticamente.
/// </summary>
public partial class RecurringExpense
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int RexId { get; set; }

    /// <summary>
    /// Designação.
    /// </summary>
    public string RexName { get; set; } = null!;

    /// <summary>
    /// Categoria.
    /// </summary>
    public int RexExcId { get; set; }

    /// <summary>
    /// Centro de custo.
    /// </summary>
    public int RexCctId { get; set; }

    /// <summary>
    /// Fornecedor.
    /// </summary>
    public int? RexCsuId { get; set; }

    /// <summary>
    /// Valor previsto.
    /// </summary>
    public decimal RexAmount { get; set; }

    /// <summary>
    /// Moeda.
    /// </summary>
    public string RexCurCode { get; set; } = null!;

    /// <summary>
    /// Periodicidade.
    /// </summary>
    public string RexFrequency { get; set; } = null!;

    /// <summary>
    /// Próxima ocorrência.
    /// </summary>
    public DateOnly RexNextDueDate { get; set; }

    /// <summary>
    /// Embarcação (quando a categoria a exige).
    /// </summary>
    public int? RexVslId { get; set; }

    /// <summary>
    /// Descrição copiada para a despesa gerada.
    /// </summary>
    public string? RexDescription { get; set; }

    /// <summary>
    /// Fim do contrato (nulo = sem fim).
    /// </summary>
    public DateOnly? RexEndDate { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool RexIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime RexCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? RexCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? RexUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? RexUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int RexRowVersion { get; set; }

    public virtual ICollection<Expense> Expense { get; set; } = new List<Expense>();

    public virtual CostCenter RexCct { get; set; } = null!;

    public virtual CompanySupplier? RexCsu { get; set; }

    public virtual Currency RexCurCodeNavigation { get; set; } = null!;

    public virtual ExpenseCategory RexExc { get; set; } = null!;

    public virtual Vessel? RexVsl { get; set; }
}
