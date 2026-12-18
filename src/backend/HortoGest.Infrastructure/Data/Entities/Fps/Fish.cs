/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Emd;
using HortoGest.Infrastructure.Data.Entities.Fss;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Peixe (espécie) — Catálogo de espécies, em especial pelágicas (carapau, sardinela, cavala).
/// </summary>
public partial class Fish
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int FshId { get; set; }

    /// <summary>
    /// Código FAO 3-alfa.
    /// </summary>
    public string? FshAsfis3aCode { get; set; }

    /// <summary>
    /// Código taxonómico ASFIS.
    /// </summary>
    public string? FshTaxocode { get; set; }

    /// <summary>
    /// Nome científico (ex.: Trachurus trecae).
    /// </summary>
    public string FshScientificName { get; set; } = null!;

    /// <summary>
    /// Nome comum FAO em inglês.
    /// </summary>
    public string? FshNameEn { get; set; }

    /// <summary>
    /// Nome comum em português.
    /// </summary>
    public string FshNamePt { get; set; } = null!;

    /// <summary>
    /// Designação comercial local (ex.: carapau, carapeta, sardinha, cavala).
    /// </summary>
    public string? FshLocalName { get; set; }

    /// <summary>
    /// Família.
    /// </summary>
    public int FshFsfId { get; set; }

    /// <summary>
    /// Grupo ISSCAAP.
    /// </summary>
    public short? FshIsscaapGroup { get; set; }

    /// <summary>
    /// Se é espécie pelágica.
    /// </summary>
    public bool FshIsPelagic { get; set; }

    /// <summary>
    /// Tamanho mínimo legal de captura/desembarque (cm), se definido.
    /// </summary>
    public decimal? FshMinLandingSizeCm { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool FshIsActive { get; set; }

    public virtual ICollection<Fishing> Fishing { get; set; } = new List<Fishing>();

    public virtual ICollection<FishingOperation> FishingOperation { get; set; } =
        new List<FishingOperation>();

    public virtual ICollection<FishingProductionAllocations> FishingProductionAllocations { get; set; } =
        new List<FishingProductionAllocations>();

    public virtual ICollection<FishingTanksVolumes> FishingTanksVolumes { get; set; } =
        new List<FishingTanksVolumes>();

    public virtual FishFamily FshFsf { get; set; } = null!;

    public virtual ICollection<KpiSnapshot> KpiSnapshot { get; set; } = new List<KpiSnapshot>();

    public virtual ICollection<Product> Product { get; set; } = new List<Product>();
}
