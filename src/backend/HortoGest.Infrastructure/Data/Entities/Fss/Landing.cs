/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Desembarque — Lote desembarcado no cais. Pode existir sem pesca associada (venda direta, FSS-RF-002) e ser reconciliado depois.
/// </summary>
public partial class Landing
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public Guid LndUid { get; set; }

    /// <summary>
    /// Código legível (ex.: D-2026-0042).
    /// </summary>
    public string LndCode { get; set; } = null!;

    /// <summary>
    /// Pesca de origem (nula até à reconciliação).
    /// </summary>
    public Guid? LndFisUid { get; set; }

    /// <summary>
    /// Embarcação.
    /// </summary>
    public int? LndVslId { get; set; }

    /// <summary>
    /// Local de desembarque.
    /// </summary>
    public int LndPorId { get; set; }

    /// <summary>
    /// Data/hora do desembarque.
    /// </summary>
    public DateTime LndLandedAt { get; set; }

    /// <summary>
    /// Observações.
    /// </summary>
    public string? LndRemarks { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool LndIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? LndOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime LndCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? LndCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? LndUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? LndUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int LndRowVersion { get; set; }

    public virtual ICollection<CashSession> CashSession { get; set; } = new List<CashSession>();

    public virtual ICollection<LandingItem> LandingItem { get; set; } = new List<LandingItem>();

    public virtual Fishing? LndFisU { get; set; }

    public virtual Device? LndOriginDev { get; set; }

    public virtual Port LndPor { get; set; } = null!;

    public virtual Vessel? LndVsl { get; set; }

    public virtual ICollection<ProductPrice> ProductPrice { get; set; } = new List<ProductPrice>();

    public virtual ICollection<SalesDocument> SalesDocument { get; set; } =
        new List<SalesDocument>();

    public virtual ICollection<LotClosure> LotClosure { get; set; } = new List<LotClosure>();

    public virtual ICollection<LotClosureItem> LotClosureItem { get; set; } =
        new List<LotClosureItem>();

    public virtual LotReconciliation? LotReconciliation { get; set; }

    /// <summary>Estado derivado (vista fss.vw_landing_status, ADR-053).</summary>
    public virtual VwLandingStatus? StatusView { get; set; }
}
