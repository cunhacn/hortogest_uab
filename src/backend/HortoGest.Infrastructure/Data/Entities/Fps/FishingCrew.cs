/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Pessoal a bordo — Tripulação planeada e presenças efetivas — base do manifesto.
/// </summary>
public partial class FishingCrew
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public Guid FscUid { get; set; }

    /// <summary>
    /// Pesca.
    /// </summary>
    public Guid FscFisUid { get; set; }

    /// <summary>
    /// Empregado.
    /// </summary>
    public int FscEmpId { get; set; }

    /// <summary>
    /// Função nesta pesca.
    /// </summary>
    public int FscEjcId { get; set; }

    /// <summary>
    /// Pontos de quinhão nesta pesca.
    /// </summary>
    public decimal? FscSharePoints { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool FscIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? FscOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime FscCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? FscCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? FscUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? FscUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int FscRowVersion { get; set; }

    public virtual EmployeeJobCategory FscEjc { get; set; } = null!;

    public virtual Employee FscEmp { get; set; } = null!;

    public virtual Fishing FscFisU { get; set; } = null!;

    public virtual Device? FscOriginDev { get; set; }
}
