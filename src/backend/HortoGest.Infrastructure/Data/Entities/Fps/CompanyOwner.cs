/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Proprietários — Especialização de Empresas: entidades proprietárias registadas de embarcações.
/// </summary>
public partial class CompanyOwner
{
    /// <summary>
    /// Identificador do proprietário.
    /// </summary>
    public int CowId { get; set; }

    /// <summary>
    /// Entidade.
    /// </summary>
    public int CowCpyId { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool CowIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime CowCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? CowCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? CowUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? CowUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int CowRowVersion { get; set; }

    public virtual Company CowCpy { get; set; } = null!;

    public virtual ICollection<Vessel> Vessel { get; set; } = new List<Vessel>();
}
