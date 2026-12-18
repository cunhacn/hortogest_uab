/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Ems;

/// <summary>
/// Desconto de adiantamento — Desconto de um adiantamento (vale) numa linha do processamento de remunerações (parte do processamento, UC-EMS-07).
/// </summary>
public partial class PayrollAdvanceDeduction
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int PadId { get; set; }

    /// <summary>
    /// Linha do processamento.
    /// </summary>
    public int PadPyiId { get; set; }

    /// <summary>
    /// Adiantamento descontado.
    /// </summary>
    public Guid PadEadUid { get; set; }

    /// <summary>
    /// Valor descontado.
    /// </summary>
    public decimal PadAmount { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime PadCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? PadCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? PadUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? PadUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int PadRowVersion { get; set; }

    public virtual PayrollItem PadPyi { get; set; } = null!;

    public virtual EmployeeAdvance PadEadU { get; set; } = null!;
}
