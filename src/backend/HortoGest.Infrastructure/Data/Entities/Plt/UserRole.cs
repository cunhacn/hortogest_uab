/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fps;

namespace HortoGest.Infrastructure.Data.Entities.Plt;

/// <summary>
/// Papéis do utilizador — Atribuição de papéis, opcionalmente restringida a uma embarcação.
/// </summary>
public partial class UserRole
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int UrsId { get; set; }

    /// <summary>
    /// Utilizador.
    /// </summary>
    public Guid UrsUsrId { get; set; }

    /// <summary>
    /// Papel.
    /// </summary>
    public string UrsRolCode { get; set; } = null!;

    /// <summary>
    /// Embarcação a que o papel se limita (nulo = todas).
    /// </summary>
    public int? UrsVslId { get; set; }

    /// <summary>
    /// Fim da atribuição (nulo = sem fim).
    /// </summary>
    public DateOnly? UrsValidTo { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime UrsCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? UrsCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? UrsUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? UrsUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int UrsRowVersion { get; set; }

    public virtual AppRole UrsRolCodeNavigation { get; set; } = null!;

    public virtual AppUser UrsUsr { get; set; } = null!;

    public virtual Vessel? UrsVsl { get; set; }
}
