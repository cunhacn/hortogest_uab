/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;
using HortoGest.Infrastructure.Data;
using HortoGest.Platform.Sync;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fss.Sync;

/// <summary>
/// Protocolo v1 (ADR-054): acrescenta aos documentos enviados ao POS a numeração, a cadeia, a assinatura e o QR
/// (DOCUMENT_CERTIFICATION), o estado de anulação e na AGT e as vias impressas, que deixaram de estar no documento.
/// </summary>
public sealed class SalesDocumentRowDecorator : ISyncRowDecorator
{
    public string Table => "SALES_DOCUMENT";

    public async Task DecorateAsync(
        HortoGestDbContext db,
        IReadOnlyList<JsonObject> rows,
        CancellationToken ct
    )
    {
        var keys = rows.Select(r =>
                Guid.TryParse(r["sdc_uid"]?.ToString(), out var g) ? g : Guid.Empty
            )
            .ToList();
        var certs = await db
            .DocumentCertification.AsNoTracking()
            .Where(c => keys.Contains(c.DceSdcUid))
            .ToDictionaryAsync(c => c.DceSdcUid, ct);
        var states = await db
            .VwSalesDocumentStatus.AsNoTracking()
            .Where(s => keys.Contains(s.SdcUid))
            .ToDictionaryAsync(s => s.SdcUid, ct);
        foreach (var r in rows)
        {
            if (!Guid.TryParse(r["sdc_uid"]?.ToString(), out var uid))
                continue;
            if (certs.TryGetValue(uid, out var c))
            {
                r["sdc_ser_id"] = c.DceSerId;
                r["sdc_number"] = c.DceNumber;
                r["sdc_document_no"] = c.DceDocumentNo;
                r["sdc_is_contingency"] = c.DceIsContingency;
                r["sdc_previous_sdc_uid"] = c.DcePreviousSdcUid?.ToString();
                r["sdc_chain_hash"] = c.DceChainHash;
                r["sdc_jws_signature"] = c.DceJwsSignature;
                r["sdc_signing_key_version"] = c.DceSigningKeyVersion;
                r["sdc_qr_payload"] = c.DceQrPayload;
            }
            if (states.TryGetValue(uid, out var s))
            {
                r["sdc_doc_status"] = s.DocStatus;
                r["sdc_agt_status"] = s.AgtStatus;
                r["sdc_agt_request_id"] = s.AgtRequestId;
                r["sdc_print_count"] = s.PrintCount;
            }
        }
    }
}
