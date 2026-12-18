/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Preços — Preço de venda por produto e período (normalmente fixado por dia/desembarque pela direção), com preço mínimo.
/// </summary>
public partial class ProductPrice
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public Guid PrcUid { get; set; }

    /// <summary>
    /// Produto.
    /// </summary>
    public int PrcPrdId { get; set; }

    /// <summary>
    /// Início da validade.
    /// </summary>
    public DateTime PrcValidFrom { get; set; }

    /// <summary>
    /// Fim da validade (nulo = em vigor).
    /// </summary>
    public DateTime? PrcValidTo { get; set; }

    /// <summary>
    /// Preço unitário sem imposto.
    /// </summary>
    public decimal PrcUnitPrice { get; set; }

    /// <summary>
    /// Preço mínimo permitido sem autorização de supervisor.
    /// </summary>
    public decimal? PrcMinUnitPrice { get; set; }

    /// <summary>
    /// Moeda.
    /// </summary>
    public string PrcCurCode { get; set; } = null!;

    /// <summary>
    /// Desembarque específico a que o preço se aplica (opcional).
    /// </summary>
    public Guid? PrcLndUid { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool PrcIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? PrcOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime PrcCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? PrcCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? PrcUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? PrcUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int PrcRowVersion { get; set; }

    public virtual Currency PrcCurCodeNavigation { get; set; } = null!;

    public virtual Landing? PrcLndU { get; set; }

    public virtual Device? PrcOriginDev { get; set; }

    public virtual Product PrcPrd { get; set; } = null!;
}
