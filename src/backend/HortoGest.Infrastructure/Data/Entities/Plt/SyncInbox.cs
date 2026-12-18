/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Plt;

/// <summary>
/// Caixa de entrada da sincronização — Mutações enviadas pelos dispositivos, com identificador gerado no cliente para processamento idempotente e registo de conflitos.
/// </summary>
public partial class SyncInbox
{
    /// <summary>
    /// Identificador da mutação (gerado no dispositivo).
    /// </summary>
    public Guid SyiMutationUid { get; set; }

    /// <summary>
    /// Dispositivo de origem.
    /// </summary>
    public Guid SyiDevId { get; set; }

    /// <summary>
    /// Tabela alvo.
    /// </summary>
    public string SyiTableName { get; set; } = null!;

    /// <summary>
    /// Chave do registo.
    /// </summary>
    public string SyiRowKey { get; set; } = null!;

    /// <summary>
    /// I, U ou D.
    /// </summary>
    public char SyiOperation { get; set; }

    /// <summary>
    /// Versão da linha que o dispositivo conhecia (deteção de conflitos).
    /// </summary>
    public int? SyiBaseRowVersion { get; set; }

    /// <summary>
    /// Dados enviados.
    /// </summary>
    public string SyiPayload { get; set; } = null!;

    /// <summary>
    /// Instante no dispositivo.
    /// </summary>
    public DateTime SyiClientCreatedAt { get; set; }

    /// <summary>
    /// Receção no servidor.
    /// </summary>
    public DateTime SyiReceivedAt { get; set; }

    /// <summary>
    /// Resultado.
    /// </summary>
    public string SyiStatus { get; set; } = null!;

    /// <summary>
    /// Detalhe (regra violada, versão do servidor em conflito).
    /// </summary>
    public string? SyiResult { get; set; }

    public virtual Device SyiDev { get; set; } = null!;
}
