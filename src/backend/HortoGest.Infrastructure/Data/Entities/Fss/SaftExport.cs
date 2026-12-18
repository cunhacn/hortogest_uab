/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Exportações SAF-T (AO) — Ficheiros SAF-T (AO) gerados por período para entrega/consulta da AGT.
/// </summary>
public partial class SaftExport
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int SfxId { get; set; }

    /// <summary>
    /// Tipo de ficheiro.
    /// </summary>
    public string SfxFileType { get; set; } = null!;

    /// <summary>
    /// Início do período.
    /// </summary>
    public DateOnly SfxPeriodStart { get; set; }

    /// <summary>
    /// Fim do período.
    /// </summary>
    public DateOnly SfxPeriodEnd { get; set; }

    /// <summary>
    /// Ficheiro XML gerado.
    /// </summary>
    public Guid SfxFileAttUid { get; set; }

    /// <summary>
    /// Data/hora de geração.
    /// </summary>
    public DateTime SfxGeneratedAt { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime SfxCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? SfxCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? SfxUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? SfxUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int SfxRowVersion { get; set; }

    public virtual Attachment SfxFileAttU { get; set; } = null!;
}
