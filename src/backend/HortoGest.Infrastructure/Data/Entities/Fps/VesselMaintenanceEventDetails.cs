/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Detalhes da manutenção — Linhas da manutenção: peças, materiais, mão-de-obra e serviços com custos.
/// </summary>
public partial class VesselMaintenanceEventDetails
{
    /// <summary>
    /// Identificador da linha.
    /// </summary>
    public int VmedId { get; set; }

    /// <summary>
    /// Manutenção.
    /// </summary>
    public int VmedVmeId { get; set; }

    /// <summary>
    /// Número da linha.
    /// </summary>
    public short VmedLineNo { get; set; }

    /// <summary>
    /// Tipo de item.
    /// </summary>
    public string VmedItemType { get; set; } = null!;

    /// <summary>
    /// Descrição do trabalho/material.
    /// </summary>
    public string VmedDescription { get; set; } = null!;

    /// <summary>
    /// Equipamento intervencionado.
    /// </summary>
    public int? VmedVeqId { get; set; }

    /// <summary>
    /// Quantidade.
    /// </summary>
    public decimal VmedQuantity { get; set; }

    /// <summary>
    /// Unidade de medida.
    /// </summary>
    public string VmedUomCode { get; set; } = null!;

    /// <summary>
    /// Custo unitário.
    /// </summary>
    public decimal VmedUnitCost { get; set; }

    /// <summary>
    /// Custo total da linha (quantidade × custo unitário).
    /// </summary>
    public decimal VmedTotalCost { get; set; }

    /// <summary>
    /// Moeda.
    /// </summary>
    public string VmedCurCode { get; set; } = null!;

    /// <summary>
    /// Despesa correspondente no EMS.
    /// </summary>
    public Guid? VmedExpUid { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool VmedIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? VmedOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime VmedCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? VmedCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? VmedUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? VmedUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int VmedRowVersion { get; set; }

    public virtual Currency VmedCurCodeNavigation { get; set; } = null!;

    public virtual Expense? VmedExpU { get; set; }

    public virtual Device? VmedOriginDev { get; set; }

    public virtual UnitOfMeasure VmedUomCodeNavigation { get; set; } = null!;

    public virtual VesselEquipment? VmedVeq { get; set; }

    public virtual VesselMaintenanceEvent VmedVme { get; set; } = null!;
}
