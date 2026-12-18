/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Emd;

/// <summary>
/// Painéis — Painéis guardados (por utilizador ou partilhados).
/// </summary>
public partial class Dashboard
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int DshId { get; set; }

    /// <summary>
    /// Nome do painel.
    /// </summary>
    public string DshName { get; set; } = null!;

    /// <summary>
    /// Dono do painel.
    /// </summary>
    public Guid DshOwnerUsrId { get; set; }

    /// <summary>
    /// Visível para outros utilizadores com acesso ao EMD.
    /// </summary>
    public bool DshIsShared { get; set; }

    /// <summary>
    /// Painel inicial do dono.
    /// </summary>
    public bool DshIsDefault { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime DshCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? DshCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? DshUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? DshUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int DshRowVersion { get; set; }

    public virtual ICollection<DashboardWidget> DashboardWidget { get; set; } =
        new List<DashboardWidget>();

    public virtual AppUser DshOwnerUsr { get; set; } = null!;
}
