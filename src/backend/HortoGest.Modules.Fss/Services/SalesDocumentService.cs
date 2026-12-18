/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Fss;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Fss.Contracts;
using HortoGest.Platform.Security;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fss.Services;

/// <summary>
/// Base dos serviços de emissão de cada subtipo do documento de venda (ADR-FSS-01): FR (UC-FSS-04), FT (UC-FSS-05),
/// RC (UC-FSS-07) e NC/ND (UC-FSS-08a). Cada serviço cria só os documentos do seu tipo, com as linhas e os pagamentos
/// (partes do documento); a numeração, a cadeia e a assinatura são do <see cref="CertificationService"/> (UC-FSS-06),
/// chamado na mesma transação. Idempotente pelo UID do documento (o POS pode reenviar sem duplicar — FSS-RN-003).
/// </summary>
public abstract class SalesDocumentService(
    HortoGestDbContext db,
    SystemParameters par,
    CertificationService certification
) : OwnerService(db)
{
    public static DateOnly LocalDate(DateTime utc) =>
        DateOnly.FromDateTime(utc.ToUniversalTime().AddHours(1)); // Africa/Luanda (UTC+1)

    public static long Cents(decimal kz) =>
        (long)Math.Round(kz * 100m, MidpointRounding.AwayFromZero);

    public static decimal Kz(long cents) => cents / 100m;

    public static NotFoundException Missing(string what) => new($"{what} inexistente.");

    protected SystemParameters Par => par;

    /// <summary>Tipos que este serviço emite.</summary>
    public abstract IReadOnlySet<string> Types { get; }

    /// <summary>Documento com linhas (FR, FT, NC, ND): cálculo AGT, preço mínimo, crédito, stock, pagamentos e certificação.</summary>
    public async Task<(Guid Uid, bool Existed, IReadOnlyList<RuleViolation> Warnings)> IssueAsync(
        IssueRequest r,
        IssueContext ctx,
        CancellationToken ct = default
    )
    {
        if (await Db.SalesDocument.AsNoTracking().AnyAsync(d => d.SdcUid == r.Uid, ct))
            return (r.Uid, true, []);
        var type = (r.DocType ?? "").ToUpperInvariant();
        if (!Types.Contains(type))
            throw new DomainException([
                new("FSS-RF-011", $"Tipo de documento {type} não suportado por este serviço."),
            ]);
        var at = When(r.IssuedAt, ctx);
        var warnings = new List<RuleViolation>();

        SalesDocument? origin = null;
        if (type is "NC" or "ND" && r.ReferenceDocumentUid is { } refUid)
            origin = await Db
                .SalesDocument.AsNoTracking()
                .FirstOrDefaultAsync(d => d.SdcUid == refUid, ct);
        var buyerUid = r.BuyerUid ?? origin?.SdcBuyUid;
        Buyer? buyer = buyerUid is null
            ? null
            : await Db.Buyer.AsNoTracking().FirstOrDefaultAsync(b => b.BuyUid == buyerUid, ct)
                ?? throw Missing("Comprador");
        var generic = await par.TextAsync("FSS_GENERIC_CUSTOMER_TAX_ID", "999999999", ct);
        var customerTaxId = origin?.SdcCustomerTaxId
            ?? NullIfBlank(buyer?.BuyTaxId)
            ?? NullIfBlank(r.CustomerTaxId)
            ?? generic;
        var customerName = origin?.SdcCustomerName
            ?? buyer?.BuyFullName
            ?? NullIfBlank(r.CustomerName)
            ?? "Consumidor final";
        var credit = type == "FT" || (type == "ND" && origin?.SdcPaymentTerms == "CREDIT");
        Landing? landing = r.LandingUid is { } lu
            ? await Db.Landing.AsNoTracking().FirstOrDefaultAsync(l => l.LndUid == lu, ct)
                ?? throw Missing("Desembarque")
            : null;

        // linhas: preço em vigor (sem preço a linha fica a 0 e a regra FSS-RF-009 recusa) e aprovação de preço manual (FSSR-006)
        var productIds = r.Lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await Db
            .Product.AsNoTracking()
            .Include(p => p.PrdTxr)
            .Where(p => productIds.Contains(p.PrdId))
            .ToDictionaryAsync(p => p.PrdId, ct);
        var supervisorRoles = (
            await par.TextAsync("FSS_PRICE_SUPERVISOR_ROLES", "MANAGEMENT,FINANCE", ct)
        )
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet();
        var lines = new List<SalesDocumentLine>();
        var results = new List<LineResult>();
        short n = 1;
        foreach (var l in r.Lines)
        {
            if (!products.TryGetValue(l.ProductId, out var p))
                throw Missing($"Produto {l.ProductId}");
            var price = await FssChecks.CurrentPriceAsync(Db, p.PrdId, landing?.LndUid, at, ct);
            var unitBase = l.UnitPrice ?? price?.PrcUnitPrice ?? 0m;
            var res = Invoicing.Line(
                l.Quantity,
                Cents(unitBase),
                Cents(l.Discount),
                p.PrdTxr.TxrPercentage,
                p.PrdTxr.TxrTaxCode
            );
            var approvedBy =
                l.UnitPrice is not null
                || l.SupervisorUsername is { Length: > 0 }
                || l.PriceApprovedBy is not null
                    ? await ApproverAsync(l, ctx, supervisorRoles, ct)
                    : null;
            results.Add(res);
            lines.Add(
                new SalesDocumentLine
                {
                    SdlUid = Guid.CreateVersion7(),
                    SdlLineNo = n++,
                    SdlPrdId = p.PrdId,
                    SdlProductCode = p.PrdCode,
                    SdlDescription = p.PrdName,
                    SdlQuantity = l.Quantity,
                    SdlUomCode = p.PrdUomCode,
                    SdlUnitPriceBase = unitBase,
                    SdlDiscountAmount = l.Discount,
                    SdlUnitPrice = Kz(res.UnitPriceCents),
                    SdlLineNetAmount = Kz(res.NetCents),
                    SdlTxrId = p.PrdTxrId,
                    SdlTaxPercent = p.PrdTxr.TxrPercentage,
                    SdlTaxAmount = Kz(res.TaxCents),
                    SdlTxeCode = p.PrdTxeCode,
                    SdlReferenceSdlUid = l.ReferenceLineUid,
                    SdlPriceApprovedBy = approvedBy,
                    SdlOriginDevId = ctx.Device?.DevId,
                }
            );
        }
        var totals = Invoicing.Totals(results);
        var due = credit && type != "FT" ? origin?.SdcDueDate ?? LocalDate(at) : (DateOnly?)null;

        var doc = new SalesDocument
        {
            SdcUid = r.Uid,
            SdcDocType = type,
            SdcDocumentDate = LocalDate(at),
            SdcSystemEntryAt = at,
            SdcBuyUid = buyer?.BuyUid,
            SdcCustomerTaxId = string.IsNullOrWhiteSpace(customerTaxId) ? generic : customerTaxId,
            SdcCustomerCountry = "AO",
            SdcCustomerName = customerName,
            SdcLndUid = landing?.LndUid ?? origin?.SdcLndUid,
            SdcFisUid = r.FishingUid ?? landing?.LndFisUid ?? origin?.SdcFisUid,
            SdcPaymentTerms = credit ? "CREDIT" : "CASH",
            SdcDueDate = due,
            SdcNetTotal = Kz(totals.NetTotal),
            SdcTaxPayable = Kz(totals.TaxPayable),
            SdcGrossTotal = Kz(totals.GrossTotal),
            SdcCurCode = "AOA",
            SdcReferenceSdcUid = origin?.SdcUid,
            SdcReason = r.Reason,
            SdcOperatorUsrId = ctx.OperatorUserId,
            SdcOriginDevId = ctx.Device?.DevId,
        };
        foreach (var l in lines)
            l.SdlSdcUid = doc.SdcUid;
        Db.SalesDocument.Add(doc);
        Db.SalesDocumentLine.AddRange(lines);
        // pagamentos da fatura-recibo (meio, referência e soma: PaymentRules, SalesDocumentRules)
        if (type == "FR")
        {
            var methods = await Db
                .PaymentMethod.AsNoTracking()
                .ToDictionaryAsync(m => m.PmtCode, ct);
            foreach (
                var p in r.Payments is { Count: > 0 }
                    ? r.Payments
                    : [new PaymentRequest("NU", Kz(totals.GrossTotal))]
            )
                Db.Payment.Add(
                    new Payment
                    {
                        PayUid = Guid.CreateVersion7(),
                        PayBuyUid = buyer?.BuyUid,
                        PayReceiptSdcUid = doc.SdcUid,
                        PayPaidAt = at,
                        PayAmount = p.Amount,
                        PayPmtId = methods.TryGetValue(p.Method, out var m) ? m.PmtId : 0,
                        PayTransactionRef = p.Reference,
                        PayCssUid = r.CashSessionUid,
                        PayOriginDevId = ctx.Device?.DevId,
                    }
                );
        }
        Outbox.Publish(
            Db,
            "FSS",
            "fss.document.issued.v1",
            new
            {
                sdcUid = doc.SdcUid,
                type,
                netTotal = doc.SdcNetTotal,
                grossTotal = doc.SdcGrossTotal,
                buyerUid = doc.SdcBuyUid,
                fisUid = doc.SdcFisUid,
                lndUid = doc.SdcLndUid,
                paymentTerms = doc.SdcPaymentTerms,
                contingency = r.Contingency,
            }
        );
        warnings.AddRange(
            await SaveCertifiedAsync(
                doc,
                new CertificationService.Request(
                    type,
                    at,
                    ctx.Device?.DevId,
                    r.Contingency,
                    r.SeriesId,
                    r.Number,
                    r.ClientChainHash
                ),
                ct
            )
        );
        await NotifyWarningsAsync(doc, warnings, ct);
        return (doc.SdcUid, false, warnings);
    }

    /// <summary>Grava o documento (com as regras em contingência como avisos) e certifica-o na mesma transação.</summary>
    protected async Task<IReadOnlyList<RuleViolation>> SaveCertifiedAsync(
        SalesDocument doc,
        CertificationService.Request cert,
        CancellationToken ct
    )
    {
        await certification.PrepareAsync(ct);
        await using var tx = Db.Database.CurrentTransaction is null
            ? await Db.Database.BeginTransactionAsync(ct)
            : null;
        Db.Changes.Warnings.Clear();
        Db.Changes.Contingency = cert.Contingency;
        try
        {
            await SaveAsync(ct);
        }
        finally
        {
            Db.Changes.Contingency = false;
        }
        var warnings = Db.Changes.Warnings.ToList();
        warnings.AddRange(await certification.CertifyAsync(doc, cert, ct));
        if (tx is not null)
            await tx.CommitAsync(ct);
        return warnings;
    }

    /// <summary>Avisos das regras (venda em contingência fora das regras comerciais) e da cadeia: notificação ao Financeiro.</summary>
    protected async Task NotifyWarningsAsync(
        SalesDocument doc,
        IReadOnlyList<RuleViolation> warnings,
        CancellationToken ct
    )
    {
        if (warnings.Count == 0)
            return;
        var no = await Db
            .DocumentCertification.AsNoTracking()
            .Where(c => c.DceSdcUid == doc.SdcUid)
            .Select(c => c.DceDocumentNo)
            .FirstOrDefaultAsync(ct);
        await Notifications.NotifyRolesAsync(
            Db,
            [Roles.Finance, Roles.Management],
            "SYSTEM",
            "WARNING",
            $"{no}: regras a rever",
            string.Join(" ", warnings.Select(w => $"{w.RuleId}: {w.Message}")),
            "SALES_DOCUMENT",
            doc.SdcUid.ToString(),
            null,
            ct
        );
        await SaveAsync(ct);
    }

    private async Task<Guid?> ApproverAsync(
        LineRequest l,
        IssueContext ctx,
        HashSet<string> supervisorRoles,
        CancellationToken ct
    )
    {
        async Task<bool> IsSupervisor(Guid u) =>
            await Db.UserRole.AnyAsync(
                r =>
                    r.UrsUsrId == u
                    && supervisorRoles.Contains(r.UrsRolCode)
                    && (
                        r.UrsValidTo == null
                        || r.UrsValidTo >= DateOnly.FromDateTime(DateTime.UtcNow)
                    ),
                ct
            );
        if (l.SupervisorUsername is { Length: > 0 } su)
        {
            var u = await Db
                .AppUser.AsNoTracking()
                .Where(x => x.UsrUsername == su && x.UsrIsActive)
                .Select(x => new
                {
                    x.UsrId,
                    Pin = x.UserCredential != null ? x.UserCredential.UcrPinHash : null,
                })
                .FirstOrDefaultAsync(ct);
            return
                u is not null
                && PosPin.Verify(l.SupervisorPin ?? "", u.Pin)
                && await IsSupervisor(u.UsrId)
                ? u.UsrId
                : null;
        }
        if (l.PriceApprovedBy is { } a && ctx.Device is not null)
            return await IsSupervisor(a) ? a : null; // PIN verificado offline no POS
        return ctx.Device is null && ctx.Roles.Overlaps(supervisorRoles)
            ? ctx.OperatorUserId
            : null; // supervisor a vender no backoffice
    }

    /// <summary>A data/hora de emissão vem do POS (o documento foi entregue ao cliente nesse momento); no backoffice é a do servidor.</summary>
    protected static DateTime When(DateTime? client, IssueContext ctx)
    {
        if (client is null || !(ctx.AllowClientTime || ctx.Device is not null))
            return DateTime.UtcNow;
        return client.Value.ToUniversalTime(); // data no futuro: regra FSSR-004 (DocumentCertificationRules)
    }

    protected static string? NullIfBlank(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
