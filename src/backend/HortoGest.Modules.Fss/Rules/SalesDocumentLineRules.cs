/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Fss;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Rules;
using HortoGest.Modules.Fss.Services;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fss.Rules;

/// <summary>Linhas: imutáveis (FSSR-004), produto ativo e com preço (FSS-RF-009), imposto e isenção (FSSR-013), preço mínimo (FSSR-006; aviso em contingência).</summary>
public sealed class SalesDocumentLineRules : EntityRule<SalesDocumentLine>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<SalesDocumentLine> e,
        CancellationToken ct
    )
    {
        if (e.Updating() || e.Deleting())
        {
            ctx.Fail(
                "FSSR-004",
                "Linhas de documentos emitidos não podem ser alteradas nem eliminadas."
            );
            return;
        }
        if (!e.Inserting())
            return;
        var l = e.Entity;
        var db = ctx.Db;
        var p = await db.FindAsync<Product>([l.SdlPrdId], ct);
        var d = await db.FindAsync<SalesDocument>([l.SdlSdcUid], ct);
        var price = d is { SdcDocType: "FT" or "FR" }
            ? await FssChecks.CurrentPriceAsync(db, l.SdlPrdId, d.SdcLndUid, d.SdcSystemEntryAt, ct)
            : null;
        if (p is not { PrdIsActive: true })
            ctx.Fail("FSS-RF-009", $"Produto {l.SdlPrdId} inexistente ou inativo.");
        if (d is { SdcDocType: "FT" or "FR" } && price is null && l.SdlUnitPriceBase == 0)
            ctx.Fail("FSS-RF-009", $"Sem preço em vigor para {l.SdlDescription}.");
        var tax = await db.FindAsync<TaxRate>([l.SdlTxrId], ct);
        foreach (var v in Invoicing.LineViolations(tax?.TxrTaxCode, l.SdlTaxPercent, l.SdlTxeCode))
            ctx.Fail(v.RuleId, v.Message);
        if (price?.PrcMinUnitPrice is { } min)
            foreach (
                var v in Invoicing.PriceViolations(
                    SalesDocumentService.Cents(l.SdlUnitPrice),
                    SalesDocumentService.Cents(min),
                    l.SdlPriceApprovedBy is not null
                )
            )
                if (ctx.Changes.Contingency)
                    ctx.Warn(v.RuleId, v.Message);
                else
                    ctx.Fail(v.RuleId, v.Message);
    }
}
