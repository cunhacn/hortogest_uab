/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Fss;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Modules.Fss.Agt;
using HortoGest.Modules.Fss.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fss.Services;

/// <summary>Projeções de leitura partilhadas pela web, pelo POS (impressão do talão) e pelos testes.</summary>
public static class Views
{
    public static async Task<object?> DocumentAsync(
        HortoGestDbContext db,
        SystemParameters par,
        Guid uid,
        CancellationToken ct = default
    )
    {
        var d = await db
            .SalesDocument.AsNoTracking()
            .Where(x => x.SdcUid == uid)
            .Select(x => new
            {
                uid = x.SdcUid,
                documentNo = x.StatusView!.DocumentNo,
                type = x.SdcDocType,
                status = x.StatusView.DocStatus,
                agtStatus = x.StatusView.AgtStatus,
                agtRequestId = x.StatusView.AgtRequestId,
                date = x.SdcDocumentDate,
                systemEntryAt = x.SdcSystemEntryAt,
                dueDate = x.SdcDueDate,
                paymentTerms = x.SdcPaymentTerms,
                buyerUid = x.SdcBuyUid,
                buyerCode = x.SdcBuyU != null ? x.SdcBuyU.BuyCode : null,
                customerTaxId = x.SdcCustomerTaxId,
                customerName = x.SdcCustomerName,
                landingUid = x.SdcLndUid,
                landingCode = x.SdcLndU != null ? x.SdcLndU.LndCode : null,
                fishingUid = x.SdcFisUid,
                fishingCode = x.SdcFisU != null ? x.SdcFisU.FisCode : null,
                netTotal = x.SdcNetTotal,
                taxPayable = x.SdcTaxPayable,
                grossTotal = x.SdcGrossTotal,
                currency = x.SdcCurCode,
                reference = x.SdcReferenceSdcU != null
                    ? new
                    {
                        uid = x.SdcReferenceSdcU.SdcUid,
                        documentNo = x.SdcReferenceSdcU.StatusView!.DocumentNo,
                    }
                    : null,
                reason = x.SdcReason,
                cancelReason = x.StatusView.CancelReason,
                cancelledAt = x.StatusView.CancelledAt,
                contingency = x.DocumentCertification!.DceIsContingency,
                chainHash = x.DocumentCertification.DceChainHash,
                signature = x.DocumentCertification.DceJwsSignature,
                qr = x.DocumentCertification.DceQrPayload,
                printCount = x.StatusView.PrintCount,
                series = x.DocumentCertification.DceSer.SerCode,
                number = x.DocumentCertification.DceNumber,
                operatorName = x.SdcOperatorUsr.UsrDisplayName,
                deviceId = x.SdcOriginDevId,
                lines = x
                    .SalesDocumentLine.OrderBy(l => l.SdlLineNo)
                    .Select(l => new
                    {
                        uid = l.SdlUid,
                        lineNo = l.SdlLineNo,
                        productId = l.SdlPrdId,
                        productCode = l.SdlProductCode,
                        description = l.SdlDescription,
                        quantity = l.SdlQuantity,
                        uom = l.SdlUomCode,
                        unitPriceBase = l.SdlUnitPriceBase,
                        discount = l.SdlDiscountAmount,
                        unitPrice = l.SdlUnitPrice,
                        netAmount = l.SdlLineNetAmount,
                        taxCode = l.SdlTxr.TxrTaxCode,
                        taxPercent = l.SdlTaxPercent,
                        taxAmount = l.SdlTaxAmount,
                        exemptionCode = l.SdlTxeCode,
                        priceApprovedBy = l.SdlPriceApprovedBy,
                    })
                    .ToList(),
                payments = x
                    .Payment.Select(p => new
                    {
                        uid = p.PayUid,
                        method = p.PayPmt.PmtCode,
                        methodName = p.PayPmt.PmtName,
                        amount = p.PayAmount,
                        reference = p.PayTransactionRef,
                        status = x.StatusView.DocStatus == "A" ? "REVERSED" : p.PayStatus,
                        allocations = p
                            .PaymentAllocation.Select(a => new
                            {
                                documentUid = a.PalSdcUid,
                                documentNo = a.PalSdcU.StatusView!.DocumentNo,
                                amount = a.PalAmount,
                            })
                            .ToList(),
                    })
                    .ToList(),
                creditNotes = x
                    .InverseSdcReferenceSdcU.Where(n => n.StatusView!.DocStatus == "N")
                    .Select(n => new
                    {
                        uid = n.SdcUid,
                        documentNo = n.StatusView!.DocumentNo,
                        type = n.SdcDocType,
                        grossTotal = n.SdcGrossTotal,
                    })
                    .ToList(),
                agt = x
                    .AgtSubmissionDocument.OrderByDescending(a => a.AgdId)
                    .Select(a => new
                    {
                        result = a.AgdResult,
                        errorCode = a.AgdErrorCode,
                        errorDesc = a.AgdErrorDesc,
                        requestId = a.AgdAgsU.AgsRequestId,
                        submittedAt = a.AgdAgsU.AgsSubmittedAt,
                    })
                    .ToList(),
                open = db
                    .VwOpenItems.Where(o => o.SdcUid == x.SdcUid)
                    .Select(o => o.OpenAmount)
                    .FirstOrDefault(),
            })
            .FirstOrDefaultAsync(ct);
        if (d is null)
            return null;
        return new
        {
            document = d,
            issuer = new
            {
                taxId = await par.TextAsync("FSS_TAXPAYER_TAX_ID", "", ct),
                name = await par.TextAsync("FSS_TAXPAYER_NAME", "Hortomar", ct),
                address = await par.TextAsync("FSS_TAXPAYER_ADDRESS", "Luanda", ct),
                software = $"{AgtService.ProductId} {AgtService.ProductVersion}",
                validationNo = await par.TextAsync("AGT_SOFTWARE_VALIDATION_NO", "", ct),
            },
            shortSignature = d.signature is null
                ? null
                : DocumentSigning.ShortSignature(d.contingency ? d.chainHash ?? "" : d.signature),
        };
    }

    /// <summary>Compradores com a posição de crédito. Os filtros aplicam-se à entidade (antes da projeção para o record).</summary>
    public static IQueryable<BuyerCreditView> BuyerCredit(
        HortoGestDbContext db,
        int overdueDays,
        System.Linq.Expressions.Expression<
            Func<HortoGest.Infrastructure.Data.Entities.Fss.Buyer, bool>
        >? filter = null
    ) =>
        (filter is null ? db.Buyer.AsNoTracking() : db.Buyer.AsNoTracking().Where(filter))
            .Where(b => !b.BuyIsDeleted)
            .OrderBy(b => b.BuyFullName)
            .Select(b => new BuyerCreditView(
                b.BuyUid,
                b.BuyCode,
                b.BuyFullName,
                b.BuyNickname,
                b.BuyTaxId,
                b.BuyIdDocNo,
                b.BuyPhone1,
                b.BuyMarketName,
                db.VwOpenItems.Any(o => o.BuyUid == b.BuyUid && o.DaysOverdue > overdueDays)
                    ? "BLOCKED"
                    : "ACTIVE",
                b.BuyIsActive,
                b.CreditView!.CreditAuthorized,
                b.CreditView.CreditLimit,
                (short)b.CreditView.TermDays,
                db.VwOpenItems.Where(o => o.BuyUid == b.BuyUid).Sum(o => o.OpenAmount) ?? 0,
                db.VwOpenItems.Where(o => o.BuyUid == b.BuyUid && o.DaysOverdue > 0)
                    .Sum(o => o.OpenAmount)
                    ?? 0,
                db.VwOpenItems.Any(o => o.BuyUid == b.BuyUid && o.DaysOverdue > overdueDays),
                b.BuyRowVersion
            ));
}
