/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Fss;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Fss.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fss.Services;

/// <summary>UC-FSS-07 — recibo de pagamento de dívida (RC) com imputação às faturas, FIFO por omissão (FSS-RF-006, FSSR-009).</summary>
[UseCase("UC-FSS-07")]
[Owns(typeof(SalesDocument), Subtypes = "RC")]
public sealed class ReceiptService(
    HortoGestDbContext db,
    SystemParameters par,
    CertificationService certification
) : SalesDocumentService(db, par, certification)
{
    private static readonly IReadOnlySet<string> Supported = new HashSet<string> { "RC" };

    public override IReadOnlySet<string> Types => Supported;

    public async Task<(Guid Uid, bool Existed)> ReceiveAsync(
        ReceiptRequest r,
        IssueContext ctx,
        CancellationToken ct = default
    )
    {
        if (await Db.SalesDocument.AsNoTracking().AnyAsync(d => d.SdcUid == r.Uid, ct))
            return (r.Uid, true);
        // valor, meio de pagamento, referência, caixa e imputação total: regras da gravação (SalesDocumentRules, PaymentRules, PaymentAllocationRules)
        var at = When(r.IssuedAt, ctx);
        var buyer = await Db
            .Buyer.AsNoTracking()
            .FirstOrDefaultAsync(b => b.BuyUid == r.BuyerUid, ct)
            ?? throw Missing("Comprador");
        var methodId = await Db
            .PaymentMethod.AsNoTracking()
            .Where(m => m.PmtCode == r.Method)
            .Select(m => (int?)m.PmtId)
            .FirstOrDefaultAsync(ct)
            ?? 0;
        IReadOnlyList<(Guid DocumentUid, long AmountCents)> allocations =
            r.Allocations is { Count: > 0 }
                ? r.Allocations.Select(a => (a.DocumentUid, Cents(a.Amount))).ToList()
            // imputação FIFO; o que sobrar sem dívida é recusado pela regra FSSR-009 (PaymentRules)
            : r.Amount > 0
                ? Invoicing
                    .AllocateFifo(
                        Cents(r.Amount),
                        await FssChecks.OpenItemsAsync(Db, buyer.BuyUid, ct)
                    )
                    .Allocations.Select(a => (a.Uid, a.Amount))
                    .ToList()
            : [];
        var ids = allocations.Select(a => a.DocumentUid).ToList();
        var numbers = await Db
            .DocumentCertification.AsNoTracking()
            .Where(c => ids.Contains(c.DceSdcUid))
            .ToDictionaryAsync(c => c.DceSdcUid, c => c.DceDocumentNo, ct);
        var generic = await Par.TextAsync("FSS_GENERIC_CUSTOMER_TAX_ID", "999999999", ct);
        var doc = new SalesDocument
        {
            SdcUid = r.Uid,
            SdcDocType = "RC",
            SdcDocumentDate = LocalDate(at),
            SdcSystemEntryAt = at,
            SdcBuyUid = buyer.BuyUid,
            SdcCustomerTaxId = string.IsNullOrWhiteSpace(buyer.BuyTaxId) ? generic : buyer.BuyTaxId,
            SdcCustomerCountry = "AO",
            SdcCustomerName = buyer.BuyFullName,
            SdcPaymentTerms = "CASH",
            SdcNetTotal = r.Amount,
            SdcTaxPayable = 0,
            SdcGrossTotal = r.Amount,
            SdcCurCode = "AOA",
            SdcOperatorUsrId = ctx.OperatorUserId,
            SdcOriginDevId = ctx.Device?.DevId,
            SdcReason = string.Join(
                "; ",
                allocations.Select(a =>
                    numbers.TryGetValue(a.DocumentUid, out var no) ? no : a.DocumentUid.ToString()
                )
            ),
        };
        Db.SalesDocument.Add(doc);
        var pay = new Payment
        {
            PayUid = Guid.CreateVersion7(),
            PayBuyUid = buyer.BuyUid,
            PayReceiptSdcUid = doc.SdcUid,
            PayPaidAt = at,
            PayAmount = r.Amount,
            PayPmtId = methodId,
            PayTransactionRef = r.Reference,
            PayCssUid = r.CashSessionUid,
            PayOriginDevId = ctx.Device?.DevId,
        };
        Db.Payment.Add(pay);
        foreach (var a in allocations)
            Db.PaymentAllocation.Add(
                new PaymentAllocation
                {
                    PalUid = Guid.CreateVersion7(),
                    PalPayUid = pay.PayUid,
                    PalSdcUid = a.DocumentUid,
                    PalAmount = Kz(a.AmountCents),
                    PalOriginDevId = ctx.Device?.DevId,
                }
            );
        Outbox.Publish(
            Db,
            "FSS",
            "fss.payment.received.v1",
            new
            {
                payUid = pay.PayUid,
                receiptUid = doc.SdcUid,
                buyerUid = buyer.BuyUid,
                amount = r.Amount,
                allocations = allocations.Select(a => new
                {
                    sdcUid = a.DocumentUid,
                    amount = Kz(a.AmountCents),
                }),
            }
        );
        // o comprador que regulariza a dívida deixa de estar bloqueado: o bloqueio é calculado (vw_buyer_credit_status, FSSR-003)
        await SaveCertifiedAsync(
            doc,
            new CertificationService.Request(
                "RC",
                at,
                ctx.Device?.DevId,
                r.Contingency,
                r.SeriesId,
                r.Number,
                null
            ),
            ct
        );
        return (doc.SdcUid, false);
    }
}
