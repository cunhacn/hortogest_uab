/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fps;

namespace HortoGest.Infrastructure.Data.Entities.Emd;

/// <summary>
/// Metas dos indicadores — Metas e limiares de alerta por indicador, período e (opcionalmente) embarcação.
/// </summary>
public partial class KpiTarget
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int KptId { get; set; }

    /// <summary>
    /// Indicador.
    /// </summary>
    public string KptKpiCode { get; set; } = null!;

    /// <summary>
    /// Embarcação (nula = empresa).
    /// </summary>
    public int? KptVslId { get; set; }

    /// <summary>
    /// Início do período.
    /// </summary>
    public DateOnly KptPeriodStart { get; set; }

    /// <summary>
    /// Fim do período.
    /// </summary>
    public DateOnly KptPeriodEnd { get; set; }

    /// <summary>
    /// Valor-meta.
    /// </summary>
    public decimal KptTargetValue { get; set; }

    /// <summary>
    /// Limiar de aviso (amarelo).
    /// </summary>
    public decimal? KptWarningValue { get; set; }

    /// <summary>
    /// Limiar crítico (vermelho) — gera notificação.
    /// </summary>
    public decimal? KptCriticalValue { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime KptCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? KptCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? KptUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? KptUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int KptRowVersion { get; set; }

    public virtual KpiDefinition KptKpiCodeNavigation { get; set; } = null!;

    public virtual Vessel? KptVsl { get; set; }

    public virtual ICollection<KpiAlert> KpiAlert { get; set; } = new List<KpiAlert>();
}
