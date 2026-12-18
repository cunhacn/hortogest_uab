/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Plt;

/// <summary>
/// Pontos de sincronização — Última versão do CHANGE_LOG recebida por cada dispositivo e âmbito.
/// </summary>
public partial class SyncCheckpoint
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public long SycId { get; set; }

    /// <summary>
    /// Dispositivo.
    /// </summary>
    public Guid SycDevId { get; set; }

    /// <summary>
    /// Âmbito da sincronização (ex.: FPS_VESSEL_1, FSS_POS).
    /// </summary>
    public string SycScope { get; set; } = null!;

    /// <summary>
    /// Última versão recebida.
    /// </summary>
    public long SycLastPulledChgId { get; set; }

    /// <summary>
    /// Último envio.
    /// </summary>
    public DateTime? SycLastPushAt { get; set; }

    /// <summary>
    /// Versão da app no último contacto.
    /// </summary>
    public string? SycAppVersion { get; set; }

    /// <summary>
    /// Última sincronização (envio ou receção).
    /// </summary>
    public DateTime? SycLastSyncAt { get; set; }

    public virtual Device SycDev { get; set; } = null!;
}
