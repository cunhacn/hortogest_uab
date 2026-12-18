/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Core;

/// <summary>
/// Tipos de porto — Tipos de porto (porto comercial, porto de pesca, cais/desembarcadouro, marina). Prefixo corrigido de PRT para PTY.
/// </summary>
public partial class PortType
{
    /// <summary>
    /// Identificador do tipo de porto.
    /// </summary>
    public int PtyId { get; set; }

    /// <summary>
    /// Designação do tipo de porto.
    /// </summary>
    public string PtyName { get; set; } = null!;

    /// <summary>
    /// Classificador de função UN/LOCODE correspondente (ex.: &apos;1&apos; porto).
    /// </summary>
    public string? PtyUnlocodeFunction { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool PtyIsActive { get; set; }

    public virtual ICollection<Port> Port { get; set; } = new List<Port>();
}
