/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Ems;

/// <summary>
/// Pagamentos de despesas — Pagamentos (totais ou parciais) das despesas aprovadas.
/// </summary>
public partial class ExpensePayment
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public Guid EpyUid { get; set; }

    /// <summary>
    /// Despesa.
    /// </summary>
    public Guid EpyExpUid { get; set; }

    /// <summary>
    /// Data/hora do pagamento.
    /// </summary>
    public DateTime EpyPaidAt { get; set; }

    /// <summary>
    /// Montante pago (na moeda da despesa).
    /// </summary>
    public decimal EpyAmount { get; set; }

    /// <summary>
    /// Meio de pagamento.
    /// </summary>
    public int EpyPmtId { get; set; }

    /// <summary>
    /// Conta da Hortomar debitada.
    /// </summary>
    public int? EpyFromBkaId { get; set; }

    /// <summary>
    /// Referência da transferência/cheque.
    /// </summary>
    public string? EpyReference { get; set; }

    /// <summary>
    /// Movimento de caixa (pagamentos em numerário).
    /// </summary>
    public Guid? EpyCsmUid { get; set; }

    /// <summary>
    /// Quem registou o pagamento.
    /// </summary>
    public Guid? EpyPaidBy { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool EpyIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? EpyOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime EpyCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? EpyCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? EpyUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? EpyUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int EpyRowVersion { get; set; }

    public virtual CashMovement? EpyCsmU { get; set; }

    public virtual Expense EpyExpU { get; set; } = null!;

    public virtual BankAccount? EpyFromBka { get; set; }

    public virtual Device? EpyOriginDev { get; set; }

    public virtual AppUser? EpyPaidByNavigation { get; set; }

    public virtual PaymentMethod EpyPmt { get; set; } = null!;
}
