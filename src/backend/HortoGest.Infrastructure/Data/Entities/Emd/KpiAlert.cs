/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fps;

namespace HortoGest.Infrastructure.Data.Entities.Emd;

/// <summary>
/// Alerta de meta — Alerta gerado quando um indicador ultrapassa o limiar de aviso ou crítico da meta (UC-EMD-06, tarefa emd.alerts).
/// </summary>
public partial class KpiAlert
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int KalId { get; set; }

    /// <summary>
    /// Indicador.
    /// </summary>
    public string KalKpiCode { get; set; } = null!;

    /// <summary>
    /// Meta.
    /// </summary>
    public int KalKptId { get; set; }

    /// <summary>
    /// Embarcação (se aplicável).
    /// </summary>
    public int? KalVslId { get; set; }

    /// <summary>
    /// Início do período avaliado.
    /// </summary>
    public DateOnly KalPeriodStart { get; set; }

    /// <summary>
    /// Nível.
    /// </summary>
    public string KalLevel { get; set; } = null!;

    /// <summary>
    /// Valor do indicador.
    /// </summary>
    public decimal KalValue { get; set; }

    /// <summary>
    /// Data/hora (UTC).
    /// </summary>
    public DateTime KalRaisedAt { get; set; }

    /// <summary>
    /// Visto pela Direção.
    /// </summary>
    public DateTime? KalAcknowledgedAt { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime KalCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? KalCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? KalUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? KalUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int KalRowVersion { get; set; }

    public virtual KpiDefinition KalKpiCodeNavigation { get; set; } = null!;

    public virtual KpiTarget KalKpt { get; set; } = null!;

    public virtual Vessel? KalVsl { get; set; }
}
