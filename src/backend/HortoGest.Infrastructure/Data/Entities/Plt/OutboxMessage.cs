/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Plt;

/// <summary>
/// Mensagens de saída (outbox) — Eventos de integração gravados na mesma transação do negócio e publicados de forma assíncrona entre subsistemas (padrão Transactional Outbox).
/// </summary>
public partial class OutboxMessage
{
    /// <summary>
    /// Identificador do evento.
    /// </summary>
    public Guid ObxId { get; set; }

    /// <summary>
    /// Módulo emissor.
    /// </summary>
    public string ObxSourceModule { get; set; } = null!;

    /// <summary>
    /// Tipo de evento (ex.: fps.fishing.completed.v1).
    /// </summary>
    public string ObxEventType { get; set; } = null!;

    /// <summary>
    /// Conteúdo (formato CloudEvents 1.0).
    /// </summary>
    public string ObxPayload { get; set; } = null!;

    /// <summary>
    /// Data/hora.
    /// </summary>
    public DateTime ObxOccurredAt { get; set; }

    /// <summary>
    /// Publicação concluída.
    /// </summary>
    public DateTime? ObxProcessedAt { get; set; }

    /// <summary>
    /// Tentativas.
    /// </summary>
    public short ObxAttempts { get; set; }

    /// <summary>
    /// Último erro.
    /// </summary>
    public string? ObxLastError { get; set; }
}
