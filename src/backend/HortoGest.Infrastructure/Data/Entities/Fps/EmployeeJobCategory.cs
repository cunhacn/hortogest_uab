/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Categoria profissional — Categoria do empregado (mestre, contramestre, maquinista, marinheiro, argoleiro, cozinheiro, vendedora, administrativo) mapeada para a ISCO-08.
/// </summary>
public partial class EmployeeJobCategory
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int EjcId { get; set; }

    /// <summary>
    /// Designação local.
    /// </summary>
    public string EjcName { get; set; } = null!;

    /// <summary>
    /// Grupo unitário ISCO-08 correspondente.
    /// </summary>
    public string? EjcIsco08Code { get; set; }

    /// <summary>
    /// Se a categoria embarca (tripulação).
    /// </summary>
    public bool EjcIsCrew { get; set; }

    /// <summary>
    /// Se pode comandar a embarcação (mestre/arrais).
    /// </summary>
    public bool EjcCanBeMaster { get; set; }

    /// <summary>
    /// Pontos de quinhão por defeito para remuneração à parte.
    /// </summary>
    public decimal EjcDefaultSharePoints { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool EjcIsActive { get; set; }

    public virtual ICollection<Employee> Employee { get; set; } = new List<Employee>();

    public virtual ICollection<FishingCrew> FishingCrew { get; set; } = new List<FishingCrew>();
}
