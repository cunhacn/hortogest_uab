/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Clima (meteorologia marinha) — Previsões e observações meteorológicas e de agitação marítima por ponto/zona.
/// </summary>
public partial class ClimateInfo
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public long CliId { get; set; }

    /// <summary>
    /// Zona de pesca (quando a previsão é por zona).
    /// </summary>
    public int? CliFiaId { get; set; }

    /// <summary>
    /// Latitude do ponto.
    /// </summary>
    public decimal CliLatitude { get; set; }

    /// <summary>
    /// Longitude do ponto.
    /// </summary>
    public decimal CliLongitude { get; set; }

    /// <summary>
    /// Instante a que os valores se referem.
    /// </summary>
    public DateTime CliValidAt { get; set; }

    /// <summary>
    /// Instante de emissão da previsão.
    /// </summary>
    public DateTime? CliIssuedAt { get; set; }

    /// <summary>
    /// TRUE se for observação registada a bordo; FALSE se previsão.
    /// </summary>
    public bool CliIsObserved { get; set; }

    /// <summary>
    /// Velocidade do vento (nós).
    /// </summary>
    public decimal? CliWindSpeedKn { get; set; }

    /// <summary>
    /// Rajada (nós).
    /// </summary>
    public decimal? CliWindGustKn { get; set; }

    /// <summary>
    /// Direção do vento (graus).
    /// </summary>
    public short? CliWindDirDeg { get; set; }

    /// <summary>
    /// Força do vento na escala de Beaufort (derivada).
    /// </summary>
    public short? CliBeaufort { get; set; }

    /// <summary>
    /// Altura significativa da onda (m).
    /// </summary>
    public decimal? CliWaveHeightM { get; set; }

    /// <summary>
    /// Período da onda (s).
    /// </summary>
    public decimal? CliWavePeriodS { get; set; }

    /// <summary>
    /// Direção da onda (graus).
    /// </summary>
    public short? CliWaveDirDeg { get; set; }

    /// <summary>
    /// Altura da ondulação (swell) (m).
    /// </summary>
    public decimal? CliSwellHeightM { get; set; }

    /// <summary>
    /// Precipitação (mm).
    /// </summary>
    public decimal? CliPrecipitationMm { get; set; }

    /// <summary>
    /// Visibilidade (km).
    /// </summary>
    public decimal? CliVisibilityKm { get; set; }

    /// <summary>
    /// Temperatura do ar (°C).
    /// </summary>
    public decimal? CliAirTempC { get; set; }

    /// <summary>
    /// Temperatura da superfície do mar (°C).
    /// </summary>
    public decimal? CliSeaSurfaceTempC { get; set; }

    /// <summary>
    /// Pressão atmosférica (hPa).
    /// </summary>
    public decimal? CliPressureHpa { get; set; }

    /// <summary>
    /// Fonte (OPEN_METEO, WINDY, CREW).
    /// </summary>
    public string CliSource { get; set; } = null!;

    /// <summary>
    /// Modelo numérico usado pela fonte.
    /// </summary>
    public string? CliModel { get; set; }

    public virtual FishingArea? CliFia { get; set; }
}
