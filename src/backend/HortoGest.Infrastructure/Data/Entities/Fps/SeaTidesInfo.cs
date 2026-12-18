/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Marés — Previsões de preia-mar/baixa-mar por porto/estação, com índice de atividade do peixe (dados externos, guardados para histórico).
/// </summary>
public partial class SeaTidesInfo
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public long StiId { get; set; }

    /// <summary>
    /// Porto/estação de referência.
    /// </summary>
    public int StiPorId { get; set; }

    /// <summary>
    /// Data/hora da maré.
    /// </summary>
    public DateTime StiEventAt { get; set; }

    /// <summary>
    /// HIGH (preia-mar) ou LOW (baixa-mar).
    /// </summary>
    public string StiEventType { get; set; } = null!;

    /// <summary>
    /// Altura da maré em metros.
    /// </summary>
    public decimal StiHeightM { get; set; }

    /// <summary>
    /// Coeficiente de maré.
    /// </summary>
    public short? StiCoefficient { get; set; }

    /// <summary>
    /// Fase da lua.
    /// </summary>
    public string? StiMoonPhase { get; set; }

    /// <summary>
    /// Índice de atividade do peixe (0-100) quando fornecido pela fonte.
    /// </summary>
    public short? StiFishActivityIndex { get; set; }

    /// <summary>
    /// Fonte (ex.: TABUA_MARES, OPEN_METEO).
    /// </summary>
    public string StiSource { get; set; } = null!;

    /// <summary>
    /// Data/hora da obtenção.
    /// </summary>
    public DateTime StiRetrievedAt { get; set; }

    public virtual Port StiPor { get; set; } = null!;
}
