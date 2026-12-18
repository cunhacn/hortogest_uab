/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Família do peixe — Famílias taxonómicas (ex.: Carangidae, Clupeidae, Scombridae).
/// </summary>
public partial class FishFamily
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int FsfId { get; set; }

    /// <summary>
    /// Nome científico da família.
    /// </summary>
    public string FsfScientificName { get; set; } = null!;

    /// <summary>
    /// Ordem taxonómica (conforme ASFIS).
    /// </summary>
    public string? FsfOrderName { get; set; }

    /// <summary>
    /// Nome comum em português.
    /// </summary>
    public string? FsfNamePt { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool FsfIsActive { get; set; }

    public virtual ICollection<Fish> Fish { get; set; } = new List<Fish>();
}
