/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Vista fps.vw_vessel_status — Estado operacional da embarcação: o da última mudança registada (ADR-053). Só de leitura.
/// </summary>
public partial class VwVesselStatus
{
    /// <summary>Embarcação.</summary>
    public int VslId { get; set; }

    /// <summary>Estado.</summary>
    public int VssId { get; set; }

    /// <summary>Código do estado.</summary>
    public string VssCode { get; set; } = null!;

    /// <summary>Designação do estado.</summary>
    public string VssNamePt { get; set; } = null!;

    /// <summary>O estado permite pescar.</summary>
    public bool VssAllowsFishing { get; set; }

    /// <summary>Desde quando.</summary>
    public DateTime StatusSince { get; set; }
}
