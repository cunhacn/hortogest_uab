/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Barcos de apoio à pesca — Barcos de apoio que participaram numa pesca e o acordo de pagamento.
/// </summary>
public partial class FishingSupportBoats
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public Guid FsbUid { get; set; }

    /// <summary>
    /// Pesca.
    /// </summary>
    public Guid FsbFisUid { get; set; }

    /// <summary>
    /// Barco de apoio.
    /// </summary>
    public int FsbBtsId { get; set; }

    /// <summary>
    /// Responsável do barco.
    /// </summary>
    public string? FsbSkipperName { get; set; }

    /// <summary>
    /// Número de pessoas.
    /// </summary>
    public short? FsbCrewCount { get; set; }

    /// <summary>
    /// Forma de pagamento acordada: dinheiro, caixas de peixe ou misto.
    /// </summary>
    public string FsbPaymentType { get; set; } = null!;

    /// <summary>
    /// Valor acordado (componente dinheiro).
    /// </summary>
    public decimal FsbAgreedAmount { get; set; }

    /// <summary>
    /// Moeda.
    /// </summary>
    public string FsbCurCode { get; set; } = null!;

    /// <summary>
    /// Caixas acordadas (componente peixe).
    /// </summary>
    public decimal FsbAgreedBoxes { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool FsbIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? FsbOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime FsbCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? FsbCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? FsbUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? FsbUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int FsbRowVersion { get; set; }

    public virtual ICollection<Expense> Expense { get; set; } = new List<Expense>();

    public virtual ICollection<FishingProductionAllocations> FishingProductionAllocations { get; set; } =
        new List<FishingProductionAllocations>();

    public virtual Boats FsbBts { get; set; } = null!;

    public virtual Currency FsbCurCodeNavigation { get; set; } = null!;

    public virtual Fishing FsbFisU { get; set; } = null!;

    public virtual Device? FsbOriginDev { get; set; }
}
