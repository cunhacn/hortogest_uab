/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fps;

namespace HortoGest.Infrastructure.Data.Entities.Ems;

/// <summary>
/// Centros de custo — Centros de custo (uma por embarcação, administração, vendas) para apuramento de resultados.
/// </summary>
public partial class CostCenter
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int CctId { get; set; }

    /// <summary>
    /// Código.
    /// </summary>
    public string CctCode { get; set; } = null!;

    /// <summary>
    /// Designação.
    /// </summary>
    public string CctName { get; set; } = null!;

    /// <summary>
    /// Tipo.
    /// </summary>
    public string CctCenterType { get; set; } = null!;

    /// <summary>
    /// Embarcação (centros do tipo VESSEL).
    /// </summary>
    public int? CctVslId { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool CctIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime CctCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? CctCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? CctUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? CctUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int CctRowVersion { get; set; }

    public virtual Vessel? CctVsl { get; set; }

    public virtual ICollection<Expense> Expense { get; set; } = new List<Expense>();

    public virtual ICollection<RecurringExpense> RecurringExpense { get; set; } =
        new List<RecurringExpense>();
}
