/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Fss;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Rules;
using HortoGest.Modules.Fss.Services;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fss.Rules;

/// <summary>
/// Documentos de venda: imutabilidade (FSSR-004), tipo e linhas (FSS-RF-011), notas de crédito/débito (FSSR-008,
/// FSS-RF-012), crédito (FSSR-001…003, 012), vencimento, lote aberto e stock (FSS-RF-014, FSSR-007), pagamentos da
/// fatura-recibo (FSS-RF-003) e recibos (FSSR-009). A numeração e a assinatura são da certificação
/// (DocumentCertificationRules) e a anulação é um facto próprio (DocumentCancellationRules). Os documentos em contingência
/// já foram entregues ao cliente: as regras comerciais passam a avisos ao Financeiro.
/// </summary>
public sealed class SalesDocumentRules : EntityRule<SalesDocument>
{
    protected override async ValueTask DeriveAsync(
        RuleContext ctx,
        EntityEntry<SalesDocument> e,
        CancellationToken ct
    )
    {
        if (!e.Inserting())
            return;
        var d = e.Entity;
        // FSS-DUE: vencimento da fatura a crédito pelo prazo do crédito em vigor (BUYER_CREDIT)
        if (d is { SdcDocType: "FT", SdcPaymentTerms: "CREDIT", SdcDueDate: null })
            d.SdcDueDate = d.SdcDocumentDate.AddDays(
                d.SdcBuyUid is { } b
                    ? (await FssChecks.CreditAsync(ctx.Db, b, d.SdcDocumentDate, ct))?.BcrTermDays
                        ?? 0
                    : 0
            );
    }

    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<SalesDocument> e,
        CancellationToken ct
    )
    {
        var d = e.Entity;
        var db = ctx.Db;
        if (e.Deleting())
        {
            ctx.Fail(
                "FSSR-004",
                "Documentos fiscais não podem ser eliminados (use nota de crédito ou anulação)."
            );
            return;
        }
        if (e.Updating())
        {
            // FSSR-004/005: imutabilidade fiscal
            if (
                e.Changed(
                    nameof(SalesDocument.SdcDocType),
                    nameof(SalesDocument.SdcDocumentDate),
                    nameof(SalesDocument.SdcSystemEntryAt),
                    nameof(SalesDocument.SdcCustomerTaxId),
                    nameof(SalesDocument.SdcCustomerName),
                    nameof(SalesDocument.SdcNetTotal),
                    nameof(SalesDocument.SdcTaxPayable),
                    nameof(SalesDocument.SdcGrossTotal),
                    nameof(SalesDocument.SdcPaymentTerms),
                    nameof(SalesDocument.SdcReferenceSdcUid),
                    nameof(SalesDocument.SdcBuyUid),
                    nameof(SalesDocument.SdcLndUid),
                    nameof(SalesDocument.SdcReason)
                )
            )
                ctx.Fail(
                    "FSSR-004",
                    "Os dados fiscais de um documento emitido não podem ser alterados (ADR-FSS-01: um documento emitido nunca é alterado)."
                );
            if (d.SdcIsDeleted)
                ctx.Fail("FSSR-004", "Documentos fiscais não podem ser eliminados.");
            return;
        }
        if (!e.Inserting())
            return;
        // FSS-RF-011: tipo e linhas
        if (d.SdcDocType is not ("FT" or "FR" or "NC" or "ND" or "RC"))
            ctx.Fail("FSS-RF-011", $"Tipo de documento {d.SdcDocType} não suportado.");
        var me = d.SdcUid;
        if (
            d.SdcDocType != "RC"
            && (
                await ctx.ProjectedAsync(
                    db.SalesDocumentLine.Where(l => l.SdlSdcUid == me),
                    l => l.SdlSdcUid == me,
                    ct
                )
            ).Count == 0
        )
            ctx.Fail("FSS-RF-011", "O documento tem de ter pelo menos uma linha.");
        // FSSR-008: documento de origem das notas de crédito e débito
        if (d.SdcDocType is "NC" or "ND")
        {
            var origin = d.SdcReferenceSdcUid is { } r
                ? await db.FindAsync<SalesDocument>([r], ct)
                : null;
            if (origin is null)
                ctx.Fail(
                    "FSSR-008",
                    "Notas de crédito/débito têm de referenciar o documento de origem."
                );
            else
            {
                if (await FssChecks.IsCancelledAsync(db, origin.SdcUid, ct))
                    ctx.Fail("FSSR-008", "O documento de origem está anulado.");
                if (origin.SdcDocType is not ("FT" or "FR"))
                    ctx.Fail("FSSR-008", "Só faturas e faturas-recibo podem ser retificadas.");
                if (d.SdcDocType == "NC")
                {
                    var ou = origin.SdcUid;
                    var notes = await ctx.ProjectedAsync(
                        db.SalesDocument.Where(n =>
                            n.SdcReferenceSdcUid == ou && n.SdcDocType == "NC"
                        ),
                        n => n.SdcReferenceSdcUid == ou && n.SdcDocType == "NC",
                        ct
                    );
                    var cancelled = await FssChecks.CancelledAsync(
                        db,
                        notes.Select(n => n.SdcUid).ToList(),
                        ct
                    );
                    var credited = notes
                        .Where(n => !cancelled.Contains(n.SdcUid))
                        .Sum(n => n.SdcGrossTotal);
                    if (Math.Round(credited, 2) > Math.Round(origin.SdcGrossTotal, 2))
                        ctx.Fail(
                            "FSSR-008",
                            $"A nota de crédito ({d.SdcGrossTotal.Normalize()}) excede o valor por regularizar do documento de origem."
                        );
                }
            }
            if (string.IsNullOrEmpty(d.SdcReason))
                ctx.Fail("FSS-RF-012", "Indique o motivo da retificação.");
        }
        // FSSR-001…003, 012: venda a crédito (avisos em contingência)
        if (d.SdcDocType == "FT")
        {
            var v = new List<RuleViolation>();
            var b = d.SdcBuyUid is { } bu ? await db.FindAsync<Buyer>([bu], ct) : null;
            if (b is null)
                v.Add(new("FSSR-001", "Vendas a crédito exigem um comprador registado."));
            else
            {
                var open = (await FssChecks.OpenItemsAsync(db, b.BuyUid, ct))
                    .Where(i => i.Uid != d.SdcUid)
                    .ToList();
                var credit = await FssChecks.CreditAsync(db, b.BuyUid, d.SdcDocumentDate, ct);
                // o bloqueio por dívida vencida (FSSR-003) é calculado pela própria verificação a partir das faturas em aberto
                v.AddRange(
                    Invoicing.CreditSaleViolations(
                        credit is { BcrCreditLimit: > 0 },
                        SalesDocumentService.Cents(credit?.BcrCreditLimit ?? 0),
                        true,
                        !string.IsNullOrEmpty(b.BuyTaxId) || !string.IsNullOrEmpty(b.BuyIdDocNo),
                        open,
                        SalesDocumentService.Cents(d.SdcGrossTotal),
                        d.SdcDocumentDate,
                        (int)await ctx.ParamAsync("FSS_CREDIT_BLOCK_OVERDUE_DAYS", 15, ct)
                    )
                );
            }
            foreach (var x in v)
                if (ctx.Changes.Contingency)
                    ctx.Warn(x.RuleId, x.Message);
                else
                    ctx.Fail(x.RuleId, x.Message);
        }
        // FSS-RF-014: venda de um lote aberto
        if (
            d.SdcLndUid is { } lot
            && d.SdcDocType is "FT" or "FR"
            && !ctx.Changes.Contingency
            && await FssChecks.LotClosedAsync(db, lot, ct)
            && await db.FindAsync<Landing>([lot], ct) is { } landing
        )
            ctx.Fail("FSS-RF-014", $"O lote {landing.LndCode} já está fechado para vendas.");
        // FSSR-007: as vendas não excedem o desembarcado do lote (avisos em contingência)
        if (d.SdcLndUid is { } stockLot && d.SdcDocType is "FT" or "FR")
            foreach (
                var prd in (
                    await ctx.ProjectedAsync(
                        db.SalesDocumentLine.Where(l => l.SdlSdcUid == me),
                        l => l.SdlSdcUid == me,
                        ct
                    )
                )
                    .Select(l => l.SdlPrdId)
                    .Distinct()
            )
            {
                var landed = (
                    await ctx.ProjectedAsync(
                        db.LandingItem.Where(x =>
                            x.LniLndUid == stockLot && x.LniPrdId == prd && !x.LniIsDeleted
                        ),
                        x => x.LniLndUid == stockLot && x.LniPrdId == prd && !x.LniIsDeleted,
                        ct
                    )
                ).Sum(x => x.LniBoxes);
                var outBoxes = await FssChecks.OutBoxesAsync(db, stockLot, prd, ct);
                if (outBoxes > landed)
                {
                    var msg =
                        $"Saídas ({outBoxes.Normalize()} caixas) excedem o desembarcado ({landed.Normalize()} caixas).";
                    if (ctx.Changes.Contingency)
                        ctx.Warn("FSSR-007", msg);
                    else
                        ctx.Fail("FSSR-007", msg);
                }
            }
        // FSS-RF-003: pagamentos da fatura-recibo somam o total
        if (d.SdcDocType == "FR")
        {
            var paid = Math.Round(
                (
                    await ctx.ProjectedAsync(
                        db.Payment.Where(p => p.PayReceiptSdcUid == me),
                        p => p.PayReceiptSdcUid == me,
                        ct
                    )
                ).Sum(p => p.PayAmount),
                2
            );
            if (paid != Math.Round(d.SdcGrossTotal, 2))
                ctx.Fail(
                    "FSS-RF-003",
                    $"A soma dos pagamentos ({paid.Normalize()}) tem de ser igual ao total do documento ({d.SdcGrossTotal.Normalize()})."
                );
        }
        // FSSR-009: recibo com valor positivo
        if (d.SdcDocType == "RC" && d.SdcGrossTotal <= 0)
            ctx.Fail("FSSR-009", "O valor recebido tem de ser positivo.");
    }
}
