/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Ems;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Licenças e certificados — Licenças de pesca e certificados da embarcação com validade (base das regras FPL-006 e FPL-007).
/// </summary>
public partial class VesselCertificate
{
    /// <summary>
    /// Identificador da licença/certificado.
    /// </summary>
    public int VceId { get; set; }

    /// <summary>
    /// Embarcação.
    /// </summary>
    public int VceVslId { get; set; }

    /// <summary>
    /// Tipo de documento.
    /// </summary>
    public int VceCetId { get; set; }

    /// <summary>
    /// Número da licença/certificado.
    /// </summary>
    public string VceNumber { get; set; } = null!;

    /// <summary>
    /// Entidade emissora.
    /// </summary>
    public string? VceIssuedBy { get; set; }

    /// <summary>
    /// Data de emissão.
    /// </summary>
    public DateOnly? VceIssueDate { get; set; }

    /// <summary>
    /// Início da validade.
    /// </summary>
    public DateOnly VceValidFrom { get; set; }

    /// <summary>
    /// Fim da validade.
    /// </summary>
    public DateOnly VceValidTo { get; set; }

    /// <summary>
    /// Arte de pesca autorizada (licenças de pesca).
    /// </summary>
    public int? VceAuthorizedFgtId { get; set; }

    /// <summary>
    /// Zona/área autorizada, conforme licença.
    /// </summary>
    public string? VceAuthorizedArea { get; set; }

    /// <summary>
    /// Custo da licença (gera despesa no EMS).
    /// </summary>
    public decimal? VceFeeAmount { get; set; }

    /// <summary>
    /// Moeda do custo.
    /// </summary>
    public string? VceFeeCurCode { get; set; }

    /// <summary>
    /// Cópia digital do documento.
    /// </summary>
    public Guid? VceDocumentAttUid { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool VceIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime VceCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? VceCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? VceUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? VceUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int VceRowVersion { get; set; }

    public virtual ICollection<Expense> Expense { get; set; } = new List<Expense>();

    public virtual FishingGearType? VceAuthorizedFgt { get; set; }

    public virtual CertificateType VceCet { get; set; } = null!;

    public virtual Attachment? VceDocumentAttU { get; set; }

    public virtual Currency? VceFeeCurCodeNavigation { get; set; }

    public virtual Vessel VceVsl { get; set; } = null!;
}
