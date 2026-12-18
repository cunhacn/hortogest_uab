/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Certificação do documento — Numeração na série, encadeamento e assinatura de cada documento de venda (UC-FSS-06, incluído na emissão). Uma por documento; o número é dado pelo servidor ou, em contingência, pelo POS; a assinatura é sempre do servidor.
/// </summary>
public partial class DocumentCertification
{
    /// <summary>
    /// Identificador (UUID v7, pode nascer offline).
    /// </summary>
    public Guid DceUid { get; set; }

    /// <summary>
    /// Documento.
    /// </summary>
    public Guid DceSdcUid { get; set; }

    /// <summary>
    /// Série.
    /// </summary>
    public int DceSerId { get; set; }

    /// <summary>
    /// Número sequencial na série.
    /// </summary>
    public int DceNumber { get; set; }

    /// <summary>
    /// Número do documento (ex.: FR HGPAB12FR2026/57).
    /// </summary>
    public string DceDocumentNo { get; set; } = null!;

    /// <summary>
    /// Emitido em contingência (sem rede, numeração do POS).
    /// </summary>
    public bool DceIsContingency { get; set; }

    /// <summary>
    /// Documento anterior na cadeia da série.
    /// </summary>
    public Guid? DcePreviousSdcUid { get; set; }

    /// <summary>
    /// Hash SHA-256 em cadeia (FSSR-004).
    /// </summary>
    public string? DceChainHash { get; set; }

    /// <summary>
    /// Assinatura JWS RS256 (FSSR-005).
    /// </summary>
    public string? DceJwsSignature { get; set; }

    /// <summary>
    /// Versão da chave usada.
    /// </summary>
    public short? DceSigningKeyVersion { get; set; }

    /// <summary>
    /// Conteúdo do código QR.
    /// </summary>
    public string? DceQrPayload { get; set; }

    /// <summary>
    /// Data/hora (UTC) da assinatura.
    /// </summary>
    public DateTime? DceSignedAt { get; set; }

    /// <summary>
    /// Marca de eliminação lógica (tombstone) propagada na sincronização offline.
    /// </summary>
    public bool DceIsDeleted { get; set; }

    /// <summary>
    /// Dispositivo onde o registo foi criado.
    /// </summary>
    public Guid? DceOriginDevId { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime DceCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? DceCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? DceUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? DceUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int DceRowVersion { get; set; }

    public virtual SalesDocument DceSdcU { get; set; } = null!;

    public virtual InvoiceSeries DceSer { get; set; } = null!;

    public virtual SalesDocument? DcePreviousSdcU { get; set; }

    public virtual Device? DceOriginDev { get; set; }
}
