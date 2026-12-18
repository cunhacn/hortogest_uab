/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Tipo de empregado — Vínculo e forma de remuneração (assalariado, avençado/à parte, diarista).
/// </summary>
public partial class EmployeeType
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int EptId { get; set; }

    /// <summary>
    /// Designação.
    /// </summary>
    public string EptName { get; set; } = null!;

    /// <summary>
    /// Esquema de remuneração.
    /// </summary>
    public string EptPayScheme { get; set; } = null!;

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool EptIsActive { get; set; }

    public virtual ICollection<Employee> Employee { get; set; } = new List<Employee>();
}
