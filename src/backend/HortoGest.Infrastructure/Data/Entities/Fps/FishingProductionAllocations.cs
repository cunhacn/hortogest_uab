/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Alocação da produção — Produto distribuído no fim da pesca que não é vendido: barcos de apoio, quinhão em peixe da tripulação, perdas/rejeições.
/// </summary>
public partial class FishingProductionAllocations
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public Guid FpaUid { get; set; }

    /// <summary>
    /// Pesca.
    /// </summary>
    public Guid FpaFisUid { get; set; }

    /// <summary>
    /// Destino.
    /// </summary>
    public string FpaAllocationType { get; set; } = null!;

    /// <summary>
    /// Barco de apoio beneficiário.
    /// </summary>
    public Guid? FpaFsbUid { get; set; }

    /// <summary>
    /// Tripulante beneficiário.
    /// </summary>
    public int? FpaEmpId { get; set; }

    /// <summary>
    /// Espécie.
    /// </summary>
    public int FpaFshId { get; set; }

    /// <summary>
    /// Número de caixas.
    /// </summary>
    public decimal FpaBoxes { get; set; }

    /// <summary>
    /// Peso (kg).
    /// </summary>
    public decimal? FpaWeightKg { get; set; }

    /// <summary>
    /// Valor estimado ao preço do dia (para custos/quinhões).
    /// </summary>
    public decimal? FpaEstimatedValue { get; set; }

    /// <summary>
    /// Observações.
    /// </summary>
    public string? FpaRemarks { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool FpaIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? FpaOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime FpaCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? FpaCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? FpaUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? FpaUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int FpaRowVersion { get; set; }

    public virtual Employee? FpaEmp { get; set; }

    public virtual Fishing FpaFisU { get; set; } = null!;

    public virtual FishingSupportBoats? FpaFsbU { get; set; }

    public virtual Fish FpaFsh { get; set; } = null!;

    public virtual Device? FpaOriginDev { get; set; }
}
