/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fps;

namespace HortoGest.Infrastructure.Data.Entities.Core;

/// <summary>
/// Países — Tabela de países e respetivas bandeiras de registo.
/// </summary>
public partial class Country
{
    /// <summary>
    /// Código ISO 3166-1 alpha-3 (ex.: AGO).
    /// </summary>
    public string CtrCode { get; set; } = null!;

    /// <summary>
    /// Código ISO 3166-1 alpha-2 (ex.: AO); usado no campo customerCountry da AGT.
    /// </summary>
    public string CtrCode2 { get; set; } = null!;

    /// <summary>
    /// Código numérico ISO 3166-1 (ex.: 024).
    /// </summary>
    public string? CtrNumericCode { get; set; }

    /// <summary>
    /// Nome do país em português.
    /// </summary>
    public string CtrNamePt { get; set; } = null!;

    /// <summary>
    /// Nome do país em inglês.
    /// </summary>
    public string? CtrNameEn { get; set; }

    /// <summary>
    /// Maritime Identification Digits (MID) atribuídos ao país (ex.: 603 para Angola), separados por vírgula.
    /// </summary>
    public string? CtrMmsiMid { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool CtrIsActive { get; set; }

    public virtual ICollection<AdminSubdivision> AdminSubdivision { get; set; } =
        new List<AdminSubdivision>();

    public virtual ICollection<Bank> Bank { get; set; } = new List<Bank>();

    public virtual ICollection<Company> Company { get; set; } = new List<Company>();

    public virtual ICollection<Employee> Employee { get; set; } = new List<Employee>();

    public virtual ICollection<Port> Port { get; set; } = new List<Port>();

    public virtual ICollection<Vessel> Vessel { get; set; } = new List<Vessel>();
}
