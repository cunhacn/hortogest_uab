/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Vista fss.vw_sales_document_status — Estado do documento de venda derivado (ADR-053): anulação, AGT, certificação e vias impressas. Só de leitura.
/// </summary>
public partial class VwSalesDocumentStatus
{
    /// <summary>Documento.</summary>
    public Guid SdcUid { get; set; }

    /// <summary>Tipo.</summary>
    public string SdcDocType { get; set; } = null!;

    /// <summary>N (normal) ou A (anulado).</summary>
    public string DocStatus { get; set; } = null!;

    /// <summary>PENDING, SENT, VALID ou INVALID.</summary>
    public string AgtStatus { get; set; } = null!;

    /// <summary>Pedido AGT.</summary>
    public string? AgtRequestId { get; set; }

    /// <summary>Número do documento.</summary>
    public string? DocumentNo { get; set; }

    /// <summary>Emitido em contingência.</summary>
    public bool? IsContingency { get; set; }

    /// <summary>Assinado pelo servidor.</summary>
    public bool IsSigned { get; set; }

    /// <summary>Vias impressas.</summary>
    public long PrintCount { get; set; }

    /// <summary>Motivo da anulação.</summary>
    public string? CancelReason { get; set; }

    /// <summary>Data da anulação.</summary>
    public DateTime? CancelledAt { get; set; }
}
