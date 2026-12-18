/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Vista fss.vw_cash_session_balance — Recebimentos e movimentos em numerário da sessão de caixa (ADR-053). Só de leitura.
/// </summary>
public partial class VwCashSessionBalance
{
    /// <summary>Sessão.</summary>
    public Guid CssUid { get; set; }

    /// <summary>Recebimentos em numerário.</summary>
    public decimal CashReceived { get; set; }

    /// <summary>Entradas de caixa.</summary>
    public decimal CashIn { get; set; }

    /// <summary>Saídas de caixa.</summary>
    public decimal CashOut { get; set; }
}
