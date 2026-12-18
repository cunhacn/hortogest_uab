/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Itens do desembarque — Quantidades desembarcadas por produto (caixas e peso).
/// </summary>
public partial class LandingItem
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public Guid LniUid { get; set; }

    /// <summary>
    /// Desembarque.
    /// </summary>
    public Guid LniLndUid { get; set; }

    /// <summary>
    /// Produto.
    /// </summary>
    public int LniPrdId { get; set; }

    /// <summary>
    /// Caixas desembarcadas.
    /// </summary>
    public decimal LniBoxes { get; set; }

    /// <summary>
    /// Peso total (kg), se pesado.
    /// </summary>
    public decimal? LniWeightKg { get; set; }

    /// <summary>
    /// Categoria de frescura (EXTRA, A, B).
    /// </summary>
    public string? LniFreshnessGrade { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool LniIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? LniOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime LniCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? LniCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? LniUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? LniUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int LniRowVersion { get; set; }

    public virtual Landing LniLndU { get; set; } = null!;

    public virtual Device? LniOriginDev { get; set; }

    public virtual Product LniPrd { get; set; } = null!;
}
