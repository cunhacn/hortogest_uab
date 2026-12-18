/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Operadores — Especialização de Empresas: entidades que operam embarcações, com período de operação.
/// </summary>
public partial class CompanyOperator
{
    /// <summary>
    /// Identificador do operador.
    /// </summary>
    public int CopId { get; set; }

    /// <summary>
    /// Entidade.
    /// </summary>
    public int CopCpyId { get; set; }

    /// <summary>
    /// Início do período de operação.
    /// </summary>
    public DateOnly CopStartDate { get; set; }

    /// <summary>
    /// Fim do período de operação (nulo = em curso).
    /// </summary>
    public DateOnly? CopEndDate { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool CopIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime CopCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? CopCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? CopUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? CopUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int CopRowVersion { get; set; }

    public virtual Company CopCpy { get; set; } = null!;

    public virtual ICollection<Vessel> Vessel { get; set; } = new List<Vessel>();
}
