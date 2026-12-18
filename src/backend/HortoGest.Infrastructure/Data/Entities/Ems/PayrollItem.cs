/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fps;

namespace HortoGest.Infrastructure.Data.Entities.Ems;

/// <summary>
/// Itens de remuneração — Remuneração de cada empregado num processamento (bruto, descontos INSS/IRT, adiantamentos, líquido).
/// </summary>
public partial class PayrollItem
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int PyiId { get; set; }

    /// <summary>
    /// Processamento.
    /// </summary>
    public int PyiPyrId { get; set; }

    /// <summary>
    /// Empregado.
    /// </summary>
    public int PyiEmpId { get; set; }

    /// <summary>
    /// Base de cálculo (salário base ou pontos de quinhão).
    /// </summary>
    public decimal PyiBasis { get; set; }

    /// <summary>
    /// Matéria coletável do IRT (bruto − INSS do trabalhador).
    /// </summary>
    public decimal PyiTaxableAmount { get; set; }

    /// <summary>
    /// Remuneração bruta.
    /// </summary>
    public decimal PyiGrossAmount { get; set; }

    /// <summary>
    /// Contribuição INSS do trabalhador.
    /// </summary>
    public decimal PyiInssEmployee { get; set; }

    /// <summary>
    /// Contribuição INSS da entidade empregadora (custo).
    /// </summary>
    public decimal PyiInssEmployer { get; set; }

    /// <summary>
    /// Imposto sobre os Rendimentos do Trabalho retido.
    /// </summary>
    public decimal PyiIrtAmount { get; set; }

    /// <summary>
    /// Valor líquido a pagar.
    /// </summary>
    public decimal PyiNetAmount { get; set; }

    /// <summary>
    /// Despesa gerada para pagamento.
    /// </summary>
    public Guid? PyiExpUid { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime PyiCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? PyiCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? PyiUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? PyiUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int PyiRowVersion { get; set; }

    public virtual Employee PyiEmp { get; set; } = null!;

    public virtual Expense? PyiExpU { get; set; }

    public virtual PayrollRun PyiPyr { get; set; } = null!;

    public virtual ICollection<PayrollAdvanceDeduction> PayrollAdvanceDeduction { get; set; } =
        new List<PayrollAdvanceDeduction>();
}
