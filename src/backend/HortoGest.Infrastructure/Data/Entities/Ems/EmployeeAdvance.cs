/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Ems;

/// <summary>
/// Adiantamentos (vales) — Adiantamentos ao pessoal a descontar no processamento seguinte.
/// </summary>
public partial class EmployeeAdvance
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public Guid EadUid { get; set; }

    /// <summary>
    /// Empregado.
    /// </summary>
    public int EadEmpId { get; set; }

    /// <summary>
    /// Data.
    /// </summary>
    public DateOnly EadAdvanceDate { get; set; }

    /// <summary>
    /// Montante.
    /// </summary>
    public decimal EadAmount { get; set; }

    /// <summary>
    /// Movimento de caixa (se pago em numerário).
    /// </summary>
    public Guid? EadCsmUid { get; set; }

    /// <summary>
    /// Motivo.
    /// </summary>
    public string? EadReason { get; set; }

    /// <summary>
    /// Meio de pagamento.
    /// </summary>
    public int? EadPmtId { get; set; }

    /// <summary>
    /// Quem registou.
    /// </summary>
    public Guid? EadRegisteredBy { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool EadIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? EadOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime EadCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? EadCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? EadUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? EadUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int EadRowVersion { get; set; }

    public virtual CashMovement? EadCsmU { get; set; }

    public virtual Employee EadEmp { get; set; } = null!;

    public virtual Device? EadOriginDev { get; set; }

    public virtual PaymentMethod? EadPmt { get; set; }

    public virtual AppUser? EadRegisteredByNavigation { get; set; }

    public virtual PayrollAdvanceDeduction? PayrollAdvanceDeduction { get; set; }

    /// <summary>Estado derivado (vista ems.vw_advance_balance, ADR-053).</summary>
    public virtual VwAdvanceBalance? BalanceView { get; set; }
}
