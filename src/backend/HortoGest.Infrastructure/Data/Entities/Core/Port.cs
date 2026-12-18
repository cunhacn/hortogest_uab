/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Fss;

namespace HortoGest.Infrastructure.Data.Entities.Core;

/// <summary>
/// Portos — Portos e locais de desembarque usados pelas operações da Hortomar.
/// </summary>
public partial class Port
{
    /// <summary>
    /// Identificador do porto.
    /// </summary>
    public int PorId { get; set; }

    /// <summary>
    /// Código UN/LOCODE (2 letras do país + 3 do local, ex.: AOLAD Luanda). Nulo para desembarcadouros sem código.
    /// </summary>
    public string? PorUnlocode { get; set; }

    /// <summary>
    /// Nome do porto/local.
    /// </summary>
    public string PorName { get; set; } = null!;

    /// <summary>
    /// Tipo de porto.
    /// </summary>
    public int PorPtyId { get; set; }

    /// <summary>
    /// País do porto.
    /// </summary>
    public string PorCtrCode { get; set; } = null!;

    /// <summary>
    /// Província.
    /// </summary>
    public string? PorSubCode { get; set; }

    /// <summary>
    /// Latitude WGS84 em graus decimais (ISO 6709).
    /// </summary>
    public decimal? PorLatitude { get; set; }

    /// <summary>
    /// Longitude WGS84 em graus decimais.
    /// </summary>
    public decimal? PorLongitude { get; set; }

    /// <summary>
    /// Referência da estação/local usado para tábua de marés.
    /// </summary>
    public string? PorTideStationRef { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool PorIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime PorCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? PorCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? PorUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? PorUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int PorRowVersion { get; set; }

    public virtual ICollection<FishingArea> FishingArea { get; set; } = new List<FishingArea>();

    public virtual ICollection<Fishing> FishingFisDeparturePor { get; set; } = new List<Fishing>();

    public virtual ICollection<Landing> Landing { get; set; } = new List<Landing>();

    public virtual Country PorCtrCodeNavigation { get; set; } = null!;

    public virtual PortType PorPty { get; set; } = null!;

    public virtual AdminSubdivision? PorSubCodeNavigation { get; set; }

    public virtual ICollection<SeaTidesInfo> SeaTidesInfo { get; set; } = new List<SeaTidesInfo>();

    public virtual ICollection<Vessel> Vessel { get; set; } = new List<Vessel>();

    public virtual ICollection<VesselMaintenanceEvent> VesselMaintenanceEvent { get; set; } =
        new List<VesselMaintenanceEvent>();
}
