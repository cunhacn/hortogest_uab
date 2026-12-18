/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Plt;

/// <summary>
/// Aprovação do dispositivo — Aprovação, bloqueio ou retirada de um tablet ou POS registado, pelo administrador (UC-PLT-03b). Vale a decisão mais recente.
/// </summary>
public partial class DeviceApproval
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int DapId { get; set; }

    /// <summary>
    /// Dispositivo.
    /// </summary>
    public Guid DapDevId { get; set; }

    /// <summary>
    /// Decisão.
    /// </summary>
    public string DapDecision { get; set; } = null!;

    /// <summary>
    /// Administrador.
    /// </summary>
    public Guid? DapDecidedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC).
    /// </summary>
    public DateTime DapDecidedAt { get; set; }

    /// <summary>
    /// Motivo.
    /// </summary>
    public string? DapReason { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime DapCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? DapCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? DapUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? DapUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int DapRowVersion { get; set; }

    public virtual Device DapDev { get; set; } = null!;
}
