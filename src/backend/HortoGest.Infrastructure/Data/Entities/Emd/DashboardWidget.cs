/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Emd;

/// <summary>
/// Componentes do painel — Gráficos/cartões de um painel, com o indicador, tipo de visualização, posição e filtros.
/// </summary>
public partial class DashboardWidget
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int DswId { get; set; }

    /// <summary>
    /// Painel.
    /// </summary>
    public int DswDshId { get; set; }

    /// <summary>
    /// Indicador apresentado.
    /// </summary>
    public string DswKpiCode { get; set; } = null!;

    /// <summary>
    /// Tipo de visualização.
    /// </summary>
    public string DswVisual { get; set; } = null!;

    /// <summary>
    /// Posição e tamanho na grelha (x, y, w, h).
    /// </summary>
    public string DswLayout { get; set; } = null!;

    /// <summary>
    /// Filtros aplicados (período, embarcação, espécie).
    /// </summary>
    public string? DswFilters { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime DswCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? DswCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? DswUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? DswUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int DswRowVersion { get; set; }

    public virtual Dashboard DswDsh { get; set; } = null!;

    public virtual KpiDefinition DswKpiCodeNavigation { get; set; } = null!;
}
