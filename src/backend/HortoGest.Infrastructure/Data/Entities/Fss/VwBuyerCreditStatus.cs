/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Vista fss.vw_buyer_credit_status — Crédito em vigor e saldo em aberto do comprador (ADR-053). Só de leitura.
/// </summary>
public partial class VwBuyerCreditStatus
{
    /// <summary>Comprador.</summary>
    public Guid BuyUid { get; set; }

    /// <summary>Limite em vigor.</summary>
    public decimal CreditLimit { get; set; }

    /// <summary>Prazo em dias.</summary>
    public int TermDays { get; set; }

    /// <summary>Tem crédito autorizado.</summary>
    public bool CreditAuthorized { get; set; }

    /// <summary>Quem autorizou.</summary>
    public Guid? AuthorizedBy { get; set; }

    /// <summary>Quando.</summary>
    public DateTime? AuthorizedAt { get; set; }

    /// <summary>Saldo em aberto.</summary>
    public decimal OpenAmount { get; set; }

    /// <summary>Maior atraso, em dias.</summary>
    public long MaxDaysOverdue { get; set; }
}
