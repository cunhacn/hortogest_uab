/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Visitantes a bordo — Pessoas a bordo que não são tripulação (fiscais, observadores, técnicos) — completam o manifesto. Origem: BOAT_TRIP_VISITOR do SQLite.
/// </summary>
public partial class FishingVisitor
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public Guid FsvUid { get; set; }

    /// <summary>
    /// Pesca.
    /// </summary>
    public Guid FsvFisUid { get; set; }

    /// <summary>
    /// Nome completo.
    /// </summary>
    public string FsvFullName { get; set; } = null!;

    /// <summary>
    /// Tipo de documento.
    /// </summary>
    public int? FsvIdtId { get; set; }

    /// <summary>
    /// Número do documento.
    /// </summary>
    public string? FsvIdDocNo { get; set; }

    /// <summary>
    /// Motivo do embarque.
    /// </summary>
    public string FsvPurpose { get; set; } = null!;

    /// <summary>
    /// Telefone E.164.
    /// </summary>
    public string? FsvPhone { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool FsvIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? FsvOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime FsvCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? FsvCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? FsvUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? FsvUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int FsvRowVersion { get; set; }

    public virtual Fishing FsvFisU { get; set; } = null!;

    public virtual IdDocumentType? FsvIdt { get; set; }

    public virtual Device? FsvOriginDev { get; set; }
}
