/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Movimentos de caixa — Entradas/saídas de numerário que não são vendas (ex.: pagamento a barco de apoio, depósito no banco).
/// </summary>
public partial class CashMovement
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public Guid CsmUid { get; set; }

    /// <summary>
    /// Sessão de caixa.
    /// </summary>
    public Guid CsmCssUid { get; set; }

    /// <summary>
    /// IN ou OUT.
    /// </summary>
    public string CsmDirection { get; set; } = null!;

    /// <summary>
    /// Montante.
    /// </summary>
    public decimal CsmAmount { get; set; }

    /// <summary>
    /// Motivo.
    /// </summary>
    public string CsmReason { get; set; } = null!;

    /// <summary>
    /// Despesa paga a partir da caixa.
    /// </summary>
    public Guid? CsmExpUid { get; set; }

    /// <summary>
    /// Data/hora.
    /// </summary>
    public DateTime CsmOccurredAt { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool CsmIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? CsmOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime CsmCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? CsmCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? CsmUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? CsmUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int CsmRowVersion { get; set; }

    public virtual CashSession CsmCssU { get; set; } = null!;

    public virtual Expense? CsmExpU { get; set; }

    public virtual Device? CsmOriginDev { get; set; }

    public virtual ICollection<EmployeeAdvance> EmployeeAdvance { get; set; } =
        new List<EmployeeAdvance>();

    public virtual ICollection<ExpensePayment> ExpensePayment { get; set; } =
        new List<ExpensePayment>();
}
