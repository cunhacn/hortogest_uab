/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Produção da pesca (estimada) — Estimativa da captura por tanque com base no enchimento — o valor real só se conhece no desembarque/venda.
/// </summary>
public partial class FishingTanksVolumes
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public Guid FtvUid { get; set; }

    /// <summary>
    /// Pesca.
    /// </summary>
    public Guid FtvFisUid { get; set; }

    /// <summary>
    /// Tanque.
    /// </summary>
    public int FtvVtdId { get; set; }

    /// <summary>
    /// Espécie predominante no tanque.
    /// </summary>
    public int FtvFshId { get; set; }

    /// <summary>
    /// Percentagem de enchimento.
    /// </summary>
    public decimal FtvFillPercent { get; set; }

    /// <summary>
    /// Volume estimado (m³) = volume do tanque × enchimento.
    /// </summary>
    public decimal FtvEstimatedVolumeM3 { get; set; }

    /// <summary>
    /// Peso estimado (kg) = volume × fator kg/m³.
    /// </summary>
    public decimal FtvEstimatedWeightKg { get; set; }

    /// <summary>
    /// Caixas estimadas = peso / peso nominal da caixa.
    /// </summary>
    public decimal? FtvEstimatedBoxes { get; set; }

    /// <summary>
    /// Instante do registo.
    /// </summary>
    public DateTime FtvRecordedAt { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool FtvIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? FtvOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime FtvCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? FtvCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? FtvUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? FtvUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int FtvRowVersion { get; set; }

    public virtual Fishing FtvFisU { get; set; } = null!;

    public virtual Fish FtvFsh { get; set; } = null!;

    public virtual Device? FtvOriginDev { get; set; }

    public virtual VesselTanksDetails FtvVtd { get; set; } = null!;
}
