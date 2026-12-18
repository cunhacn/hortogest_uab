/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Globalization;
using System.Text.Json.Nodes;
using HortoGest.Domain.Fss;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Fss.Services;
using HortoGest.Modules.Fss.Signing;
using HortoGest.Platform.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HortoGest.Modules.Fss.Agt;

/// <summary>
/// Comunicação dos documentos à AGT (FSSR-005, UC-FSS-11): agrupa documentos assinados por comunicar em lotes de até 30,
/// envia registarFactura com jwsSoftwareSignature, regista o requestID e consulta o estado da validação.
/// Documentos de contingência seguem o mesmo caminho assim que chegam do POS.
/// </summary>
/// <remarks>UC-FSS-11a — comunicação à AGT (fss.AGT_SUBMISSION e os documentos de cada envio); o estado AGT do documento é derivado (vw_sales_document_status).</remarks>
[UseCase("UC-FSS-11a")]
[Owns(typeof(AgtSubmission))]
[Owns(typeof(AgtSubmissionDocument))]
public sealed class AgtService(
    HortoGestDbContext context,
    IAgtClient agt,
    ISigningKeyProvider keys,
    SystemParameters par,
    ILogger<AgtService> log
) : OwnerService(context)
{
    private HortoGestDbContext db => Db;

    public const string ProductId = "HortoGest",
        ProductVersion = "1.0.0";

    private static string Dec(decimal v) => v.ToString("0.00", CultureInfo.InvariantCulture);

    public async Task<object> RunAsync(CancellationToken ct = default)
    {
        var sent = 0;
        var batches = 0;
        var errors = 0;
        var batchSize = Math.Clamp(await par.IntAsync("AGT_BATCH_SIZE", 30, ct), 1, 30);
        for (var i = 0; i < 20; i++)
        {
            var docs = await db
                .SalesDocument.AsNoTracking()
                .Where(d => d.StatusView!.AgtStatus == "PENDING" && d.StatusView.IsSigned)
                .OrderBy(d => d.SdcSystemEntryAt)
                .ThenBy(d => d.SdcUid)
                .Take(batchSize)
                .AsSplitQuery() // linhas e pagamentos em consultas separadas
                .Include(d => d.SalesDocumentLine)
                    .ThenInclude(l => l.SdlTxr)
                .Include(d => d.SdcReferenceSdcU)
                    .ThenInclude(r => r!.DocumentCertification)
                .Include(d => d.Payment)
                    .ThenInclude(p => p.PayPmt)
                .Include(d => d.DocumentCertification)
                .Include(d => d.DocumentCancellation)
                .ToListAsync(ct);
            if (docs.Count == 0)
                break;
            var ok = await SubmitAsync(docs, ct);
            batches++;
            if (ok)
                sent += docs.Count;
            else
            {
                errors++;
                break;
            }
        }
        var polled = await PollAsync(ct);
        return new
        {
            mode = agt.Mode,
            batches,
            sent,
            errors,
            polled,
        };
    }

    public async Task<JsonObject> SoftwareInfoAsync(CancellationToken ct)
    {
        var detail = new JsonObject
        {
            ["productId"] = ProductId,
            ["productVersion"] = ProductVersion,
            ["softwareValidationNumber"] = await par.TextAsync(
                "AGT_SOFTWARE_VALIDATION_NO",
                "",
                ct
            ),
        };
        var key = await keys.GetAsync(FileSigningKeyProvider.Software, ct);
        return new JsonObject
        {
            ["softwareInfoDetail"] = detail,
            ["jwsSoftwareSignature"] = DocumentSigning.SignJws(detail.ToJsonString(), key.Key),
        };
    }

    /// <summary>Documento no formato do pedido registarFactura (estrutura documents[] da especificação AGT).</summary>
    public static JsonObject ToAgtDocument(SalesDocument d)
    {
        var credit = d.SdcDocType is "NC" or "RC";
        var j = new JsonObject
        {
            ["documentNo"] = d.DocumentNo(),
            ["documentStatus"] = d.DocStatus().ToString(),
            ["jwsDocumentSignature"] = d.Jws(),
            ["documentDate"] = d.SdcDocumentDate.ToString("yyyy-MM-dd"),
            ["documentType"] = d.SdcDocType,
            ["systemEntryDate"] = d
                .SdcSystemEntryAt.ToUniversalTime()
                .ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"),
            ["customerCountry"] = d.SdcCustomerCountry,
            ["customerTaxID"] = d.SdcCustomerTaxId,
            ["companyName"] = d.SdcCustomerName,
            ["contingencyIndicator"] = d.Contingency() ? "C" : "N",
            ["lines"] = new JsonArray(
                d.SalesDocumentLine.OrderBy(l => l.SdlLineNo)
                    .Select(l =>
                        (JsonNode)
                            new JsonObject
                            {
                                ["lineNumber"] = l.SdlLineNo,
                                ["productCode"] = l.SdlProductCode,
                                ["productDescription"] = l.SdlDescription,
                                ["quantity"] = l.SdlQuantity,
                                ["unitOfMeasure"] = l.SdlUomCode,
                                ["unitPrice"] = Dec(l.SdlUnitPrice),
                                ["unitPriceBase"] = Dec(l.SdlUnitPriceBase),
                                [credit ? "debitAmount" : "creditAmount"] = Dec(l.SdlLineNetAmount),
                                ["taxes"] = new JsonArray(
                                    new JsonObject
                                    {
                                        ["taxType"] = l.SdlTxr.TxrTaxType,
                                        ["taxCountry"] = l.SdlTxr.TxrRegion,
                                        ["taxCode"] = l.SdlTxr.TxrTaxCode,
                                        ["taxPercentage"] = Dec(l.SdlTaxPercent),
                                        ["taxContribution"] = Dec(l.SdlTaxAmount),
                                        ["taxExemptionCode"] = l.SdlTxeCode,
                                    }
                                ),
                                ["settlementAmount"] = Dec(l.SdlSettlementAmount),
                            }
                    )
                    .ToArray()
            ),
            ["documentTotals"] = new JsonObject
            {
                ["taxPayable"] = Dec(d.SdcTaxPayable),
                ["netTotal"] = Dec(d.SdcNetTotal),
                ["grossTotal"] = Dec(d.SdcGrossTotal),
                ["currency"] = new JsonObject { ["currencyCode"] = d.SdcCurCode },
            },
        };
        if (d.DocStatus() == 'A')
            j["documentCancelReason"] = d.CancelReason();
        if (d.SdcReferenceSdcU is { } r)
            j["referenceInfo"] = new JsonObject
            {
                ["reference"] = r.DocumentNo(),
                ["reason"] = d.SdcReason,
            };
        if (d.SdcDocType is "FR" or "RC")
            j["paymentReceipt"] = new JsonObject
            {
                ["paymentMechanisms"] = new JsonArray(
                    d.Payment.Where(p => p.PayStatus != "REVERSED")
                        .Select(p =>
                            (JsonNode)
                                new JsonObject
                                {
                                    ["paymentMechanism"] = p.PayPmt.PmtCode,
                                    ["paymentAmount"] = Dec(p.PayAmount),
                                    ["paymentDate"] = SalesDocumentService
                                        .LocalDate(p.PayPaidAt)
                                        .ToString("yyyy-MM-dd"),
                                }
                        )
                        .ToArray()
                ),
            };
        return j;
    }

    private async Task<bool> SubmitAsync(List<SalesDocument> docs, CancellationToken ct)
    {
        var submissionUuid = Guid.CreateVersion7();
        var request = new JsonObject
        {
            ["schemaVersion"] = "2.0",
            ["submissionUUID"] = submissionUuid.ToString(),
            ["taxRegistrationNumber"] = await par.TextAsync("FSS_TAXPAYER_TAX_ID", "", ct),
            ["submissionTimeStamp"] = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"),
            ["softwareInfo"] = await SoftwareInfoAsync(ct),
            ["numberOfEntries"] = docs.Count,
            ["documents"] = new JsonArray(docs.Select(d => (JsonNode)ToAgtDocument(d)).ToArray()),
        };
        AgtSubmitResult res;
        try
        {
            res = await agt.RegisterInvoicesAsync(request, ct);
        }
        catch (HttpRequestException e)
        {
            log.LogWarning(e, "AGT indisponível; {N} documento(s) ficam por comunicar", docs.Count);
            return false;
        }
        var sub = new AgtSubmission
        {
            AgsUid = Guid.CreateVersion7(),
            AgsSubmissionUuid = submissionUuid,
            AgsRequestId = res.RequestId,
            AgsSubmittedAt = DateTime.UtcNow,
            AgsDocumentCount = (short)docs.Count,
            AgsHttpStatus = (short)res.HttpStatus,
            AgsValidationStatus = res.RequestId is null ? "ERROR" : "SENT",
            AgsResponse = res.Raw,
        };
        db.AgtSubmission.Add(sub);
        // os documentos ficam enviados (SENT, derivado) só quando a AGT aceita o pedido; senão continuam por comunicar
        if (res.RequestId is not null)
            foreach (var d in docs)
                db.AgtSubmissionDocument.Add(
                    new AgtSubmissionDocument
                    {
                        AgdAgsUid = sub.AgsUid,
                        AgdSdcUid = d.SdcUid,
                        AgdResult = "PENDING",
                    }
                );
        else
            await Notifications.NotifyRolesAsync(
                db,
                [Roles.Admin, Roles.Finance],
                "AGT_REJECTION",
                "CRITICAL",
                "AGT recusou o envio de documentos",
                string.Join(
                    "; ",
                    res.Errors.Select(e => $"{e.Code} {e.Description} {e.DocumentNo}")
                ),
                "AGT_SUBMISSION",
                sub.AgsUid.ToString(),
                null,
                ct
            );
        await SaveAsync(ct);
        return res.RequestId is not null;
    }

    private async Task<int> PollAsync(CancellationToken ct)
    {
        var subs = await db
            .AgtSubmission.Where(s =>
                (s.AgsValidationStatus == "SENT" || s.AgsValidationStatus == "PROCESSING")
                && s.AgsRequestId != null
            )
            .OrderBy(s => s.AgsSubmittedAt)
            .Take(50)
            .ToListAsync(ct);
        var taxId = await par.TextAsync("FSS_TAXPAYER_TAX_ID", "", ct);
        foreach (var s in subs)
        {
            var req = new JsonObject
            {
                ["schemaVersion"] = "2.0",
                ["submissionId"] = Guid.CreateVersion7().ToString(),
                ["taxRegistrationNumber"] = taxId,
                ["submissionTimeStamp"] = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"),
                ["softwareInfo"] = await SoftwareInfoAsync(ct),
                ["requestID"] = s.AgsRequestId,
            };
            AgtStatusResult st;
            try
            {
                st = await agt.GetStatusAsync(req, ct);
            }
            catch (HttpRequestException)
            {
                break;
            }
            s.AgsLastCheckedAt = DateTime.UtcNow;
            if (st.Processing)
            {
                s.AgsValidationStatus = "PROCESSING";
                continue;
            }
            s.AgsValidationStatus = "DONE";
            s.AgsResponse = st.Raw;
            var lines = await db
                .AgtSubmissionDocument.Where(a => a.AgdAgsUid == s.AgsUid)
                .Include(a => a.AgdSdcU)
                    .ThenInclude(d => d.DocumentCertification)
                .ToListAsync(ct);
            foreach (var a in lines)
            {
                var r = st.Documents.FirstOrDefault(x => x.DocumentNo == a.AgdSdcU.DocumentNo());
                if (r is null)
                    continue;
                a.AgdResult = r.Valid ? "VALID" : "INVALID";
                a.AgdErrorCode = r.Errors.FirstOrDefault()?.Code;
                a.AgdErrorDesc = r.Errors.FirstOrDefault()?.Description;
                if (!r.Valid)
                {
                    Outbox.Publish(
                        db,
                        "FSS",
                        "fss.agt.rejected.v1",
                        new
                        {
                            sdcUid = a.AgdSdcUid,
                            documentNo = r.DocumentNo,
                            errorCode = a.AgdErrorCode,
                        }
                    );
                    await Notifications.NotifyRolesAsync(
                        db,
                        [Roles.Finance, Roles.Admin],
                        "AGT_REJECTION",
                        "CRITICAL",
                        $"AGT recusou {r.DocumentNo}",
                        $"{a.AgdErrorCode} {a.AgdErrorDesc}. Emita o documento de retificação adequado.",
                        "SALES_DOCUMENT",
                        a.AgdSdcUid.ToString(),
                        null,
                        ct
                    );
                }
            }
        }
        await SaveAsync(ct);
        return subs.Count;
    }
}
