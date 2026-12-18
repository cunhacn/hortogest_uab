/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Plt;

/// <summary>
/// Registo de alterações (sincronização) — Feed de alterações monotónico usado pelos dispositivos para obter apenas o que mudou (pull incremental). Preenchido por triggers.
/// </summary>
public partial class ChangeLog
{
    /// <summary>
    /// Versão global (monotónica).
    /// </summary>
    public long ChgId { get; set; }

    /// <summary>
    /// Tabela alterada.
    /// </summary>
    public string ChgTableName { get; set; } = null!;

    /// <summary>
    /// Chave do registo.
    /// </summary>
    public string ChgRowKey { get; set; } = null!;

    /// <summary>
    /// I insert, U update, D delete lógico.
    /// </summary>
    public char ChgOperation { get; set; }

    /// <summary>
    /// Embarcação de âmbito (para filtrar o que cada tablet recebe).
    /// </summary>
    public int? ChgScopeVslId { get; set; }

    /// <summary>
    /// Data/hora.
    /// </summary>
    public DateTime ChgChangedAt { get; set; }
}
