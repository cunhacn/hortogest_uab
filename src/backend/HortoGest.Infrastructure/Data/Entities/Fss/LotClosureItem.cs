/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Saída do lote (não venda) — Saídas do lote que não são vendas: quinhão em peixe, barcos de apoio pagos em peixe, perdas, doações e acertos (UC-FSS-15). Substitui STOCK_MOVEMENT; as vendas saem das linhas dos documentos.
/// </summary>
public partial class LotClosureItem
{
    /// <summary>
    /// Identificador (UUID v7, pode nascer offline).
    /// </summary>
    public Guid LciUid { get; set; }

    /// <summary>
    /// Lote.
    /// </summary>
    public Guid LciLndUid { get; set; }

    /// <summary>
    /// Produto.
    /// </summary>
    public int LciPrdId { get; set; }

    /// <summary>
    /// Tipo de saída.
    /// </summary>
    public string LciItemType { get; set; } = null!;

    /// <summary>
    /// Caixas (negativas só em acertos).
    /// </summary>
    public decimal LciBoxes { get; set; }

    /// <summary>
    /// Peso em kg.
    /// </summary>
    public decimal? LciWeightKg { get; set; }

    /// <summary>
    /// Tripulante (quinhão em peixe).
    /// </summary>
    public int? LciEmpId { get; set; }

    /// <summary>
    /// Barco de apoio.
    /// </summary>
    public Guid? LciFsbUid { get; set; }

    /// <summary>
    /// Motivo.
    /// </summary>
    public string? LciReason { get; set; }

    /// <summary>
    /// Data/hora (UTC).
    /// </summary>
    public DateTime LciOccurredAt { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool LciIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? LciOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime LciCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? LciCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? LciUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? LciUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int LciRowVersion { get; set; }

    public virtual Landing LciLndU { get; set; } = null!;

    public virtual Product LciPrd { get; set; } = null!;

    public virtual Employee? LciEmp { get; set; }

    public virtual FishingSupportBoats? LciFsbU { get; set; }

    public virtual Device? LciOriginDev { get; set; }
}
