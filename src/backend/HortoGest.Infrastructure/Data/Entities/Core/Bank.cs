/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Core;

/// <summary>
/// Bancos comerciais — Bancos usados pela Hortomar, sócios, empregados e compradores (pagamentos por transferência e TPA).
/// </summary>
public partial class Bank
{
    /// <summary>
    /// Identificador do banco.
    /// </summary>
    public int BnkId { get; set; }

    /// <summary>
    /// Nome do banco.
    /// </summary>
    public string BnkName { get; set; } = null!;

    /// <summary>
    /// Business Identifier Code (8 ou 11 caracteres).
    /// </summary>
    public string? BnkBic { get; set; }

    /// <summary>
    /// País do banco.
    /// </summary>
    public string BnkCtrCode { get; set; } = null!;

    /// <summary>
    /// Código do banco no sistema de pagamentos nacional (componente do IBAN angolano).
    /// </summary>
    public string? BnkLocalCode { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool BnkIsActive { get; set; }

    public virtual ICollection<BankAccount> BankAccount { get; set; } = new List<BankAccount>();

    public virtual Country BnkCtrCodeNavigation { get; set; } = null!;
}
