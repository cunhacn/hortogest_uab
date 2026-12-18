/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Sessões de caixa — Abertura e fecho de caixa por operador/dispositivo, com conferência do numerário.
/// </summary>
public partial class CashSession
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public Guid CssUid { get; set; }

    /// <summary>
    /// Dispositivo (POS).
    /// </summary>
    public Guid CssDevId { get; set; }

    /// <summary>
    /// Operador.
    /// </summary>
    public Guid CssOperatorUsrId { get; set; }

    /// <summary>
    /// Desembarque principal da sessão.
    /// </summary>
    public Guid? CssLndUid { get; set; }

    /// <summary>
    /// Abertura.
    /// </summary>
    public DateTime CssOpenedAt { get; set; }

    /// <summary>
    /// Fundo de maneio inicial.
    /// </summary>
    public decimal CssOpeningFloat { get; set; }

    /// <summary>
    /// Fecho.
    /// </summary>
    public DateTime? CssClosedAt { get; set; }

    /// <summary>
    /// Numerário contado no fecho.
    /// </summary>
    public decimal? CssCountedCash { get; set; }

    /// <summary>
    /// Estado.
    /// </summary>
    public string CssStatus { get; set; } = null!;

    /// <summary>
    /// Justificação da diferença de caixa (FSSR-011).
    /// </summary>
    public string? CssRemarks { get; set; }

    /// <summary>
    /// Quem validou o fecho (Financeiro).
    /// </summary>
    public Guid? CssVerifiedBy { get; set; }

    /// <summary>
    /// Quando foi validado o fecho.
    /// </summary>
    public DateTime? CssVerifiedAt { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool CssIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? CssOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime CssCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? CssCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? CssUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? CssUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int CssRowVersion { get; set; }

    public virtual ICollection<CashMovement> CashMovement { get; set; } = new List<CashMovement>();

    public virtual Device CssDev { get; set; } = null!;

    public virtual Landing? CssLndU { get; set; }

    public virtual AppUser CssOperatorUsr { get; set; } = null!;

    public virtual Device? CssOriginDev { get; set; }

    public virtual AppUser? CssVerifiedByNavigation { get; set; }

    public virtual ICollection<Payment> Payment { get; set; } = new List<Payment>();

    /// <summary>Estado derivado (vista fss.vw_cash_session_balance, ADR-053).</summary>
    public virtual VwCashSessionBalance? BalanceView { get; set; }
}
