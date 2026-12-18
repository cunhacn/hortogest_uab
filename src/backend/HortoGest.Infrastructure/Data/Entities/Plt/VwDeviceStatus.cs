/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Plt;

/// <summary>
/// Vista plt.vw_device_status — Estado do dispositivo, última sincronização e versão da app (ADR-053). Só de leitura.
/// </summary>
public partial class VwDeviceStatus
{
    /// <summary>Dispositivo.</summary>
    public Guid DevId { get; set; }

    /// <summary>PENDING, ACTIVE, BLOCKED ou RETIRED.</summary>
    public string Status { get; set; } = null!;

    /// <summary>Última decisão.</summary>
    public DateTime? DecidedAt { get; set; }

    /// <summary>Administrador.</summary>
    public Guid? DecidedBy { get; set; }

    /// <summary>Última sincronização.</summary>
    public DateTime? LastSyncAt { get; set; }

    /// <summary>Versão da app.</summary>
    public string? AppVersion { get; set; }
}
