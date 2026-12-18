/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Séries de faturação — Séries de numeração autorizadas pela AGT (serviço solicitarSerie), uma por tipo de documento, ano, estabelecimento e dispositivo — permite numeração offline sem colisões.
/// </summary>
public partial class InvoiceSeries
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int SerId { get; set; }

    /// <summary>
    /// Código da série atribuído pela AGT (seriesCode).
    /// </summary>
    public string SerCode { get; set; } = null!;

    /// <summary>
    /// Tipo de documento AGT (FT, FR, NC, ND, RC, RG, ...).
    /// </summary>
    public string SerDocType { get; set; } = null!;

    /// <summary>
    /// Ano da série.
    /// </summary>
    public short SerSeriesYear { get; set; }

    /// <summary>
    /// Estabelecimento (SEDE ou filial registada no Portal do Contribuinte).
    /// </summary>
    public string SerEstablishmentNo { get; set; } = null!;

    /// <summary>
    /// Dispositivo POS a que a série está atribuída (nulo = backoffice).
    /// </summary>
    public Guid? SerDevId { get; set; }

    /// <summary>
    /// Série de contingência (seriesContingencyIndicator = C).
    /// </summary>
    public bool SerIsContingency { get; set; }

    /// <summary>
    /// Primeiro número autorizado.
    /// </summary>
    public int SerFirstNo { get; set; }

    /// <summary>
    /// Último número autorizado (authorizedQuantity).
    /// </summary>
    public int? SerLastNo { get; set; }

    /// <summary>
    /// Estado da série.
    /// </summary>
    public string SerStatus { get; set; } = null!;

    /// <summary>
    /// Resposta do serviço solicitarSerie.
    /// </summary>
    public string? SerAgtResponse { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime SerCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? SerCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? SerUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? SerUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int SerRowVersion { get; set; }

    public virtual Device? SerDev { get; set; }
}
