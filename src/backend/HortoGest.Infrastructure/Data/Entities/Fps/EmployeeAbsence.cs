/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Ausências — Ausências do pessoal (necessárias para o Relatório do Pessoal, FPS-RF-005.c). Apenas o tipo é registado — sem dados clínicos.
/// </summary>
public partial class EmployeeAbsence
{
    /// <summary>
    /// Identificador da ausência.
    /// </summary>
    public Guid EabUid { get; set; }

    /// <summary>
    /// Empregado.
    /// </summary>
    public int EabEmpId { get; set; }

    /// <summary>
    /// Tipo de ausência.
    /// </summary>
    public string EabAbsenceType { get; set; } = null!;

    /// <summary>
    /// Início.
    /// </summary>
    public DateOnly EabStartDate { get; set; }

    /// <summary>
    /// Fim.
    /// </summary>
    public DateOnly EabEndDate { get; set; }

    /// <summary>
    /// Observações (sem informação clínica).
    /// </summary>
    public string? EabRemarks { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool EabIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? EabOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime EabCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? EabCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? EabUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? EabUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int EabRowVersion { get; set; }

    public virtual Employee EabEmp { get; set; } = null!;

    public virtual Device? EabOriginDev { get; set; }
}
