/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Plt;

/// <summary>
/// Registo de auditoria — Histórico imutável (append-only) das ações dos utilizadores — exigido também pela certificação AGT.
/// </summary>
public partial class AuditLog
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public long AudId { get; set; }

    /// <summary>
    /// Data/hora.
    /// </summary>
    public DateTime AudOccurredAt { get; set; }

    /// <summary>
    /// Utilizador.
    /// </summary>
    public Guid? AudUsrId { get; set; }

    /// <summary>
    /// Dispositivo.
    /// </summary>
    public Guid? AudDevId { get; set; }

    /// <summary>
    /// Ação (LOGIN, CREATE, UPDATE, DELETE, ISSUE_INVOICE, CANCEL_INVOICE, APPROVE, EXPORT...).
    /// </summary>
    public string AudAction { get; set; } = null!;

    /// <summary>
    /// Entidade.
    /// </summary>
    public string? AudEntityName { get; set; }

    /// <summary>
    /// Chave do registo.
    /// </summary>
    public string? AudEntityKey { get; set; }

    /// <summary>
    /// Valores anteriores.
    /// </summary>
    public string? AudOldValues { get; set; }

    /// <summary>
    /// Valores novos.
    /// </summary>
    public string? AudNewValues { get; set; }

    /// <summary>
    /// Endereço IP.
    /// </summary>
    public string? AudIpAddress { get; set; }

    /// <summary>
    /// Identificador de correlação (W3C Trace Context).
    /// </summary>
    public string? AudCorrelationId { get; set; }
}
