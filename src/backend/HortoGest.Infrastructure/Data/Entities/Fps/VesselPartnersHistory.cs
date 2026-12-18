/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Histórico de quotas dos sócios — Movimentos nas quotas: entrada/saída de sócios, transferências, aumentos de capital.
/// </summary>
public partial class VesselPartnersHistory
{
    /// <summary>
    /// Identificador do movimento.
    /// </summary>
    public int VphId { get; set; }

    /// <summary>
    /// Embarcação.
    /// </summary>
    public int VphVslId { get; set; }

    /// <summary>
    /// Sócio afetado.
    /// </summary>
    public int VphCppId { get; set; }

    /// <summary>
    /// Tipo de movimento.
    /// </summary>
    public string VphChangeType { get; set; } = null!;

    /// <summary>
    /// Data de eficácia do movimento.
    /// </summary>
    public DateOnly VphEffectiveDate { get; set; }

    /// <summary>
    /// Percentagem antes do movimento.
    /// </summary>
    public decimal VphOldPercent { get; set; }

    /// <summary>
    /// Percentagem após o movimento.
    /// </summary>
    public decimal VphNewPercent { get; set; }

    /// <summary>
    /// Valor envolvido (preço da transferência ou capital).
    /// </summary>
    public decimal? VphAmount { get; set; }

    /// <summary>
    /// Moeda do valor.
    /// </summary>
    public string? VphCurCode { get; set; }

    /// <summary>
    /// Sócio contraparte numa transferência.
    /// </summary>
    public int? VphCounterpartyCppId { get; set; }

    /// <summary>
    /// Documento de suporte (acordo, escritura).
    /// </summary>
    public Guid? VphDocumentAttUid { get; set; }

    /// <summary>
    /// Observações.
    /// </summary>
    public string? VphRemarks { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime VphCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? VphCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? VphUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? VphUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int VphRowVersion { get; set; }

    public virtual CompanyPartner? VphCounterpartyCpp { get; set; }

    public virtual CompanyPartner VphCpp { get; set; } = null!;

    public virtual Currency? VphCurCodeNavigation { get; set; }

    public virtual Attachment? VphDocumentAttU { get; set; }

    public virtual Vessel VphVsl { get; set; } = null!;
}
