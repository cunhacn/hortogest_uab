/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Plt;

/// <summary>
/// Cópia de segurança — Registo de cada cópia de segurança da base da empresa (UC-PLT-10).
/// </summary>
public partial class BackupRecord
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int BkrId { get; set; }

    /// <summary>
    /// Início.
    /// </summary>
    public DateTime BkrStartedAt { get; set; }

    /// <summary>
    /// Fim.
    /// </summary>
    public DateTime? BkrFinishedAt { get; set; }

    /// <summary>
    /// Tamanho.
    /// </summary>
    public long? BkrSizeBytes { get; set; }

    /// <summary>
    /// Local de armazenamento.
    /// </summary>
    public string BkrLocation { get; set; } = null!;

    /// <summary>
    /// Resultado.
    /// </summary>
    public string BkrResult { get; set; } = null!;

    /// <summary>
    /// Mensagem de erro.
    /// </summary>
    public string? BkrMessage { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime BkrCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? BkrCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? BkrUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? BkrUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int BkrRowVersion { get; set; }
}
