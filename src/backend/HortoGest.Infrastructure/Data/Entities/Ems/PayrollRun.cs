/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Ems;

/// <summary>
/// Processamento de remunerações — Processamento de salários mensais ou de quinhões por pesca (remuneração à parte).
/// </summary>
public partial class PayrollRun
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int PyrId { get; set; }

    /// <summary>
    /// Tipo de processamento.
    /// </summary>
    public string PyrRunType { get; set; } = null!;

    /// <summary>
    /// Início do período.
    /// </summary>
    public DateOnly PyrPeriodStart { get; set; }

    /// <summary>
    /// Fim do período.
    /// </summary>
    public DateOnly PyrPeriodEnd { get; set; }

    /// <summary>
    /// Pesca (processamentos CATCH_SHARE).
    /// </summary>
    public Guid? PyrFisUid { get; set; }

    /// <summary>
    /// Montante a repartir pela tripulação (CATCH_SHARE).
    /// </summary>
    public decimal? PyrSharePoolAmount { get; set; }

    /// <summary>
    /// Receita líquida da pesca usada no cálculo (CATCH_SHARE).
    /// </summary>
    public decimal? PyrNetRevenueAoa { get; set; }

    /// <summary>
    /// Custos comuns da viagem usados no cálculo (CATCH_SHARE).
    /// </summary>
    public decimal? PyrCommonCostsAoa { get; set; }

    /// <summary>
    /// Percentagem da tripulação usada (EMS_CREW_SHARE_PERCENT no momento do cálculo).
    /// </summary>
    public decimal? PyrCrewPercent { get; set; }

    /// <summary>
    /// Total do INSS da entidade empregadora (custo).
    /// </summary>
    public decimal PyrTotalEmployerInss { get; set; }

    /// <summary>
    /// Quando foi aprovado.
    /// </summary>
    public DateTime? PyrApprovedAt { get; set; }

    /// <summary>
    /// Estado.
    /// </summary>
    public string PyrStatus { get; set; } = null!;

    /// <summary>
    /// Total bruto.
    /// </summary>
    public decimal PyrTotalGross { get; set; }

    /// <summary>
    /// Total líquido.
    /// </summary>
    public decimal PyrTotalNet { get; set; }

    /// <summary>
    /// Aprovado por.
    /// </summary>
    public Guid? PyrApprovedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime PyrCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? PyrCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? PyrUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? PyrUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int PyrRowVersion { get; set; }

    public virtual ICollection<PayrollItem> PayrollItem { get; set; } = new List<PayrollItem>();

    public virtual AppUser? PyrApprovedByNavigation { get; set; }

    public virtual Fishing? PyrFisU { get; set; }
}
