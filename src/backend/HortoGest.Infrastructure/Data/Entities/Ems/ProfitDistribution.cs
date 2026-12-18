/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Ems;

/// <summary>
/// Apuramento e distribuição de resultados — Apuramento do resultado por embarcação e período e montante distribuível aos sócios (FPS-RF-004).
/// </summary>
public partial class ProfitDistribution
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int PdsId { get; set; }

    /// <summary>
    /// Embarcação.
    /// </summary>
    public int PdsVslId { get; set; }

    /// <summary>
    /// Início do período.
    /// </summary>
    public DateOnly PdsPeriodStart { get; set; }

    /// <summary>
    /// Fim do período.
    /// </summary>
    public DateOnly PdsPeriodEnd { get; set; }

    /// <summary>
    /// Receitas (vendas líquidas) do período.
    /// </summary>
    public decimal PdsRevenueAoa { get; set; }

    /// <summary>
    /// Despesas imputadas do período.
    /// </summary>
    public decimal PdsExpensesAoa { get; set; }

    /// <summary>
    /// Resultado = receitas − despesas.
    /// </summary>
    public decimal PdsResultAoa { get; set; }

    /// <summary>
    /// Montante retido (reservas/fundo de manutenção).
    /// </summary>
    public decimal PdsRetainedAoa { get; set; }

    /// <summary>
    /// Montante a distribuir.
    /// </summary>
    public decimal PdsDistributableAoa { get; set; }

    /// <summary>
    /// Estado.
    /// </summary>
    public string PdsStatus { get; set; } = null!;

    /// <summary>
    /// Aprovado por.
    /// </summary>
    public Guid? PdsApprovedBy { get; set; }

    /// <summary>
    /// Quando foi aprovada.
    /// </summary>
    public DateTime? PdsApprovedAt { get; set; }

    /// <summary>
    /// Observações (ex.: fundamento da retenção).
    /// </summary>
    public string? PdsRemarks { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime PdsCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? PdsCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? PdsUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? PdsUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int PdsRowVersion { get; set; }

    public virtual AppUser? PdsApprovedByNavigation { get; set; }

    public virtual Vessel PdsVsl { get; set; } = null!;

    public virtual ICollection<ProfitDistributionShare> ProfitDistributionShare { get; set; } =
        new List<ProfitDistributionShare>();
}
