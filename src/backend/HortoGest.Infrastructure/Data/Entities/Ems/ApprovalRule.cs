/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Ems;

/// <summary>
/// Regras de aprovação — Limites de valor por categoria que definem quem aprova as despesas (segregação de funções).
/// </summary>
public partial class ApprovalRule
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int AprId { get; set; }

    /// <summary>
    /// Categoria (nula = todas).
    /// </summary>
    public int? AprExcId { get; set; }

    /// <summary>
    /// Valor mínimo (AOA) a partir do qual a regra se aplica.
    /// </summary>
    public decimal AprMinAmountAoa { get; set; }

    /// <summary>
    /// Valor máximo (nulo = sem limite).
    /// </summary>
    public decimal? AprMaxAmountAoa { get; set; }

    /// <summary>
    /// Papel que pode aprovar.
    /// </summary>
    public string AprApproverRole { get; set; } = null!;

    /// <summary>
    /// Nível sequencial (1 = primeira aprovação).
    /// </summary>
    public short AprApprovalLevel { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool AprIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime AprCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? AprCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? AprUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? AprUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int AprRowVersion { get; set; }

    public virtual AppRole AprApproverRoleNavigation { get; set; } = null!;

    public virtual ExpenseCategory? AprExc { get; set; }
}
