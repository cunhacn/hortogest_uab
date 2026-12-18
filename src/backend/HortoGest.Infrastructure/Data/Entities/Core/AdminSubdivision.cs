/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fss;

namespace HortoGest.Infrastructure.Data.Entities.Core;

/// <summary>
/// Subdivisões administrativas — Províncias/regiões de cada país, usadas em moradas de compradores, portos e empresas.
/// </summary>
public partial class AdminSubdivision
{
    /// <summary>
    /// Código ISO 3166-2 (ex.: AO-LUA, AO-BGU, AO-NAM).
    /// </summary>
    public string SubCode { get; set; } = null!;

    /// <summary>
    /// País a que pertence a subdivisão.
    /// </summary>
    public string SubCtrCode { get; set; } = null!;

    /// <summary>
    /// Nome da subdivisão (ex.: Luanda, Benguela, Namibe).
    /// </summary>
    public string SubName { get; set; } = null!;

    /// <summary>
    /// Categoria da subdivisão segundo a norma (ex.: província).
    /// </summary>
    public string? SubCategory { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool SubIsActive { get; set; }

    public virtual ICollection<Buyer> Buyer { get; set; } = new List<Buyer>();

    public virtual ICollection<Company> Company { get; set; } = new List<Company>();

    public virtual ICollection<Port> Port { get; set; } = new List<Port>();

    public virtual Country SubCtrCodeNavigation { get; set; } = null!;
}
