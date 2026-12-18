/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Sócios da embarcação — Quotas atuais de cada sócio por embarcação (regras FPL-008 e FPL-009).
/// </summary>
public partial class VesselPartners
{
    /// <summary>
    /// Identificador da quota.
    /// </summary>
    public int VspId { get; set; }

    /// <summary>
    /// Embarcação.
    /// </summary>
    public int VspVslId { get; set; }

    /// <summary>
    /// Sócio.
    /// </summary>
    public int VspCppId { get; set; }

    /// <summary>
    /// Percentagem da participação (0 &lt; x ≤ 100). A soma das quotas ativas de uma embarcação tem de ser 100% (FPL-009).
    /// </summary>
    public decimal VspSharePercent { get; set; }

    /// <summary>
    /// Capital investido pelo sócio.
    /// </summary>
    public decimal? VspCapitalAmount { get; set; }

    /// <summary>
    /// Moeda do capital investido.
    /// </summary>
    public string? VspCapitalCurCode { get; set; }

    /// <summary>
    /// Data de início da participação.
    /// </summary>
    public DateOnly VspStartDate { get; set; }

    /// <summary>
    /// Data de fim da participação (nulo = em vigor).
    /// </summary>
    public DateOnly? VspEndDate { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool VspIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime VspCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? VspCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? VspUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? VspUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int VspRowVersion { get; set; }

    public virtual Currency? VspCapitalCurCodeNavigation { get; set; }

    public virtual CompanyPartner VspCpp { get; set; } = null!;

    public virtual Vessel VspVsl { get; set; } = null!;
}
