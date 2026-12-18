/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Plt;

/// <summary>
/// Notificações — Alertas e notificações enviados aos utilizadores (meteorologia, licenças, manutenções, dívidas, metas).
/// </summary>
public partial class Notification
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public Guid NtfUid { get; set; }

    /// <summary>
    /// Destinatário.
    /// </summary>
    public Guid NtfUsrId { get; set; }

    /// <summary>
    /// Canal.
    /// </summary>
    public string NtfChannel { get; set; } = null!;

    /// <summary>
    /// Tipo.
    /// </summary>
    public string NtfNotificationType { get; set; } = null!;

    /// <summary>
    /// Gravidade.
    /// </summary>
    public string NtfSeverity { get; set; } = null!;

    /// <summary>
    /// Título.
    /// </summary>
    public string NtfTitle { get; set; } = null!;

    /// <summary>
    /// Mensagem.
    /// </summary>
    public string NtfBody { get; set; } = null!;

    /// <summary>
    /// Entidade relacionada.
    /// </summary>
    public string? NtfEntityName { get; set; }

    /// <summary>
    /// Chave relacionada.
    /// </summary>
    public string? NtfEntityKey { get; set; }

    /// <summary>
    /// Envio.
    /// </summary>
    public DateTime? NtfSentAt { get; set; }

    /// <summary>
    /// Leitura.
    /// </summary>
    public DateTime? NtfReadAt { get; set; }

    /// <summary>
    /// Estado.
    /// </summary>
    public string NtfStatus { get; set; } = null!;

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime NtfCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? NtfCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? NtfUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? NtfUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int NtfRowVersion { get; set; }

    public virtual AppUser NtfUsr { get; set; } = null!;
}
