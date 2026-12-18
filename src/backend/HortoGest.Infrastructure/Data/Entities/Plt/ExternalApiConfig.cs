/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Plt;

/// <summary>
/// Configuração de APIs externas — Fontes externas (Open-Meteo, Windy, tábua de marés, AIS, AGT) configuradas pelo Administrador; segredos ficam no cofre.
/// </summary>
public partial class ExternalApiConfig
{
    /// <summary>
    /// Código (OPEN_METEO_MARINE, WINDY_POINT, TIDES, AIS, AGT_FE).
    /// </summary>
    public string ExaCode { get; set; } = null!;

    /// <summary>
    /// URL base.
    /// </summary>
    public string ExaBaseUrl { get; set; } = null!;

    /// <summary>
    /// Referência da chave de API no cofre de segredos.
    /// </summary>
    public string? ExaSecretRef { get; set; }

    /// <summary>
    /// Intervalo de atualização (minutos).
    /// </summary>
    public int ExaPollIntervalMin { get; set; }

    /// <summary>
    /// Quota diária de pedidos.
    /// </summary>
    public int? ExaDailyQuota { get; set; }

    /// <summary>
    /// Última chamada bem-sucedida.
    /// </summary>
    public DateTime? ExaLastSuccessAt { get; set; }

    /// <summary>
    /// Último erro.
    /// </summary>
    public string? ExaLastError { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool ExaIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime ExaCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? ExaCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? ExaUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? ExaUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int ExaRowVersion { get; set; }
}
