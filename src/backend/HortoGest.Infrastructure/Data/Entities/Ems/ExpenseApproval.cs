/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Ems;

/// <summary>
/// Aprovações de despesas — Decisões de aprovação/rejeição por nível e por submissão (rasto da segregação de funções, EMSR-002/003).
/// </summary>
public partial class ExpenseApproval
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public long EapId { get; set; }

    /// <summary>
    /// Despesa.
    /// </summary>
    public Guid EapExpUid { get; set; }

    /// <summary>
    /// Submissão a que a decisão respeita.
    /// </summary>
    public short EapRound { get; set; }

    /// <summary>
    /// Nível de aprovação.
    /// </summary>
    public short EapLevel { get; set; }

    /// <summary>
    /// Papel exigido pela regra.
    /// </summary>
    public string EapRole { get; set; } = null!;

    /// <summary>
    /// Decisão.
    /// </summary>
    public string EapDecision { get; set; } = null!;

    /// <summary>
    /// Quem decidiu.
    /// </summary>
    public Guid EapUsrId { get; set; }

    /// <summary>
    /// Quando.
    /// </summary>
    public DateTime EapDecidedAt { get; set; }

    /// <summary>
    /// Comentário ou motivo da rejeição.
    /// </summary>
    public string? EapComment { get; set; }

    /// <summary>
    /// A decisão fecha o circuito de aprovação da ronda (último nível aprovado ou rejeição).
    /// </summary>
    public bool EapIsFinal { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime EapCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? EapCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? EapUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? EapUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int EapRowVersion { get; set; }

    public virtual Expense EapExpU { get; set; } = null!;

    public virtual AppRole EapRoleNavigation { get; set; } = null!;

    public virtual AppUser EapUsr { get; set; } = null!;
}
