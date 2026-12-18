/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Submissões à AGT — Pedidos registarFactura enviados à AGT (máx. 30 documentos por pedido) e seu estado de validação.
/// </summary>
public partial class AgtSubmission
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public Guid AgsUid { get; set; }

    /// <summary>
    /// submissionUUID enviado (idempotência).
    /// </summary>
    public Guid AgsSubmissionUuid { get; set; }

    /// <summary>
    /// requestID devolvido pela AGT.
    /// </summary>
    public string? AgsRequestId { get; set; }

    /// <summary>
    /// Instante do envio.
    /// </summary>
    public DateTime AgsSubmittedAt { get; set; }

    /// <summary>
    /// Número de documentos (numberOfEntries).
    /// </summary>
    public short AgsDocumentCount { get; set; }

    /// <summary>
    /// Código HTTP da resposta.
    /// </summary>
    public short? AgsHttpStatus { get; set; }

    /// <summary>
    /// Estado da validação assíncrona.
    /// </summary>
    public string AgsValidationStatus { get; set; } = null!;

    /// <summary>
    /// Resposta completa (para auditoria).
    /// </summary>
    public string? AgsResponse { get; set; }

    /// <summary>
    /// Última consulta de estado.
    /// </summary>
    public DateTime? AgsLastCheckedAt { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime AgsCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? AgsCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? AgsUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? AgsUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int AgsRowVersion { get; set; }

    public virtual ICollection<AgtSubmissionDocument> AgtSubmissionDocument { get; set; } =
        new List<AgtSubmissionDocument>();
}
