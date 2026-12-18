/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Tipo de licença/certificado — Tipos de licenças e certificados da embarcação (licença de pesca, navegabilidade, meios de salvação, rádio, seguro, sanitário).
/// </summary>
public partial class CertificateType
{
    /// <summary>
    /// Identificador do tipo.
    /// </summary>
    public int CetId { get; set; }

    /// <summary>
    /// Código (FISHING_LICENSE, SEAWORTHINESS, SAFETY, RADIO, INSURANCE, SANITARY).
    /// </summary>
    public string CetCode { get; set; } = null!;

    /// <summary>
    /// Designação.
    /// </summary>
    public string CetNamePt { get; set; } = null!;

    /// <summary>
    /// Entidade emissora habitual.
    /// </summary>
    public string? CetIssuingAuthority { get; set; }

    /// <summary>
    /// Se a validade deste documento é obrigatória para planear/iniciar pescas (FPL-006).
    /// </summary>
    public bool CetRequiredForFishing { get; set; }

    /// <summary>
    /// Antecedência do alerta de renovação, em dias.
    /// </summary>
    public short CetRenewalLeadDays { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool CetIsActive { get; set; }

    public virtual ICollection<VesselCertificate> VesselCertificate { get; set; } =
        new List<VesselCertificate>();
}
