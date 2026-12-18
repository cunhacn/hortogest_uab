/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Documentos submetidos — Resultado da validação AGT por documento.
/// </summary>
public partial class AgtSubmissionDocument
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public long AgdId { get; set; }

    /// <summary>
    /// Submissão.
    /// </summary>
    public Guid AgdAgsUid { get; set; }

    /// <summary>
    /// Documento.
    /// </summary>
    public Guid AgdSdcUid { get; set; }

    /// <summary>
    /// Resultado.
    /// </summary>
    public string AgdResult { get; set; } = null!;

    /// <summary>
    /// Código de erro AGT (ex.: E09, E46).
    /// </summary>
    public string? AgdErrorCode { get; set; }

    /// <summary>
    /// Descrição do erro.
    /// </summary>
    public string? AgdErrorDesc { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime AgdCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? AgdCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? AgdUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? AgdUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int AgdRowVersion { get; set; }

    public virtual AgtSubmission AgdAgsU { get; set; } = null!;

    public virtual SalesDocument AgdSdcU { get; set; } = null!;
}
