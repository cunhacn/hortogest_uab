/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Tipo de motor — Tipo de motor instalado. Prefixo corrigido de VET para VEN (colisão com Tipos de Eventos).
/// </summary>
public partial class VesselEngineType
{
    /// <summary>
    /// Identificador do tipo de motor.
    /// </summary>
    public int VenId { get; set; }

    /// <summary>
    /// Designação (ex.: Diesel interior, Fora de borda a gasolina).
    /// </summary>
    public string VenName { get; set; } = null!;

    /// <summary>
    /// Combustível (DIESEL, GASOLINE, OTHER).
    /// </summary>
    public string VenFuelType { get; set; } = null!;

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool VenIsActive { get; set; }

    public virtual ICollection<Vessel> Vessel { get; set; } = new List<Vessel>();
}
