/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Ems;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Meios de pagamento — Meios de pagamento (numerário, cartão Multicaixa/TPA, transferência, referência). Origem: PAYMENT_TYPE do SQLite.
/// </summary>
public partial class PaymentMethod
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int PmtId { get; set; }

    /// <summary>
    /// Código SAF-T PaymentMechanism (ex.: NU numerário, CD cartão de débito, TB transferência).
    /// </summary>
    public string PmtCode { get; set; } = null!;

    /// <summary>
    /// Designação.
    /// </summary>
    public string PmtName { get; set; } = null!;

    /// <summary>
    /// Exige referência da transação (ex.: talão TPA).
    /// </summary>
    public bool PmtRequiresReference { get; set; }

    /// <summary>
    /// Afeta o saldo físico de caixa.
    /// </summary>
    public bool PmtIsCash { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool PmtIsActive { get; set; }

    public virtual ICollection<EmployeeAdvance> EmployeeAdvance { get; set; } =
        new List<EmployeeAdvance>();

    public virtual ICollection<ExpensePayment> ExpensePayment { get; set; } =
        new List<ExpensePayment>();

    public virtual ICollection<Payment> Payment { get; set; } = new List<Payment>();
}
