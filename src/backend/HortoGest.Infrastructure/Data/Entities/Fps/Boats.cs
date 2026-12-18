/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Barcos de apoio — Pequenas embarcações (botes/chatas) contratadas para apoiar o cerco.
/// </summary>
public partial class Boats
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int BtsId { get; set; }

    /// <summary>
    /// Nome do barco.
    /// </summary>
    public string BtsName { get; set; } = null!;

    /// <summary>
    /// Matrícula.
    /// </summary>
    public string? BtsRegistrationNo { get; set; }

    /// <summary>
    /// Proprietário.
    /// </summary>
    public int? BtsOwnerCpyId { get; set; }

    /// <summary>
    /// Comprimento (m).
    /// </summary>
    public decimal? BtsLengthM { get; set; }

    /// <summary>
    /// Potência do motor (cv).
    /// </summary>
    public decimal? BtsEngineHp { get; set; }

    /// <summary>
    /// Telefone de contacto.
    /// </summary>
    public string? BtsContactPhone { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool BtsIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime BtsCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? BtsCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? BtsUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? BtsUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int BtsRowVersion { get; set; }

    public virtual Company? BtsOwnerCpy { get; set; }

    public virtual ICollection<FishingSupportBoats> FishingSupportBoats { get; set; } =
        new List<FishingSupportBoats>();
}
