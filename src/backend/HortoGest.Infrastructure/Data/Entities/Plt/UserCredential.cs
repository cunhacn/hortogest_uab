/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Plt;

/// <summary>
/// Credenciais do utilizador — PIN do utilizador (bordo e supervisor do POS) e indicação do segundo fator ativo (UC-PLT-14). O segredo TOTP fica no Identity do catálogo.
/// </summary>
public partial class UserCredential
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int UcrId { get; set; }

    /// <summary>
    /// Utilizador.
    /// </summary>
    public Guid UcrUsrId { get; set; }

    /// <summary>
    /// Hash do PIN (PBKDF2).
    /// </summary>
    public string? UcrPinHash { get; set; }

    /// <summary>
    /// Segundo fator ativo.
    /// </summary>
    public bool UcrTwoFactorEnabled { get; set; }

    /// <summary>
    /// Última alteração.
    /// </summary>
    public DateTime UcrChangedAt { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime UcrCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? UcrCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? UcrUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? UcrUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int UcrRowVersion { get; set; }

    public virtual AppUser UcrUsr { get; set; } = null!;
}
