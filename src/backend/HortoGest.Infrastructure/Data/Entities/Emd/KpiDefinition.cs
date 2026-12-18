/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;

namespace HortoGest.Infrastructure.Data.Entities.Emd;

/// <summary>
/// Definição de indicadores — Catálogo de indicadores (KPI) com fórmula, unidade, perspetiva Balanced Scorecard e tipo (leading/lagging).
/// </summary>
public partial class KpiDefinition
{
    /// <summary>
    /// Código do indicador (ex.: CPUE_KG_PER_DAY).
    /// </summary>
    public string KpiCode { get; set; } = null!;

    /// <summary>
    /// Designação.
    /// </summary>
    public string KpiName { get; set; } = null!;

    /// <summary>
    /// Descrição e interpretação.
    /// </summary>
    public string KpiDescription { get; set; } = null!;

    /// <summary>
    /// Fórmula de cálculo (documental).
    /// </summary>
    public string KpiFormula { get; set; } = null!;

    /// <summary>
    /// Unidade do valor.
    /// </summary>
    public string? KpiUomCode { get; set; }

    /// <summary>
    /// Rótulo da unidade (ex.: kg/dia, %, Kz).
    /// </summary>
    public string? KpiUnitLabel { get; set; }

    /// <summary>
    /// Perspetiva BSC.
    /// </summary>
    public string KpiPerspective { get; set; } = null!;

    /// <summary>
    /// LEADING (antecipa resultados) ou LAGGING (mede resultados).
    /// </summary>
    public string KpiIndicatorType { get; set; } = null!;

    /// <summary>
    /// Sentido desejável.
    /// </summary>
    public string KpiDirection { get; set; } = null!;

    /// <summary>
    /// Vista/materialized view que calcula o indicador.
    /// </summary>
    public string KpiSourceView { get; set; } = null!;

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool KpiIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime KpiCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? KpiCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? KpiUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? KpiUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int KpiRowVersion { get; set; }

    public virtual ICollection<DashboardWidget> DashboardWidget { get; set; } =
        new List<DashboardWidget>();

    public virtual ICollection<KpiSnapshot> KpiSnapshot { get; set; } = new List<KpiSnapshot>();

    public virtual ICollection<KpiTarget> KpiTarget { get; set; } = new List<KpiTarget>();

    public virtual UnitOfMeasure? KpiUomCodeNavigation { get; set; }
}
