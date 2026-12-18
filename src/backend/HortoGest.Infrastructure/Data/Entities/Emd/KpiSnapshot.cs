/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fps;

namespace HortoGest.Infrastructure.Data.Entities.Emd;

/// <summary>
/// Valores dos indicadores — Valores pré-calculados por dia/embarcação/espécie para garantir tempos de resposta &lt; 20 s (EMD-RN-002).
/// </summary>
public partial class KpiSnapshot
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public long KpsId { get; set; }

    /// <summary>
    /// Indicador.
    /// </summary>
    public string KpsKpiCode { get; set; } = null!;

    /// <summary>
    /// Dia a que o valor respeita.
    /// </summary>
    public DateOnly KpsSnapshotDate { get; set; }

    /// <summary>
    /// Embarcação (nula = total).
    /// </summary>
    public int? KpsVslId { get; set; }

    /// <summary>
    /// Espécie (nula = todas).
    /// </summary>
    public int? KpsFshId { get; set; }

    /// <summary>
    /// Valor calculado.
    /// </summary>
    public decimal KpsValue { get; set; }

    /// <summary>
    /// Data/hora do cálculo.
    /// </summary>
    public DateTime KpsComputedAt { get; set; }

    public virtual Fish? KpsFsh { get; set; }

    public virtual KpiDefinition KpsKpiCodeNavigation { get; set; } = null!;

    public virtual Vessel? KpsVsl { get; set; }
}
