/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fss.Rules;

/// <summary>
/// Certificação (UC-FSS-06): série ativa do tipo, do dispositivo e do regime (FSSR-004), numeração sem falhas e dentro do
/// bloco, número do documento bem formado, data não futura, e imutabilidade da numeração e da assinatura (FSSR-004/005).
/// </summary>
public sealed class DocumentCertificationRules : EntityRule<DocumentCertification>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<DocumentCertification> e,
        CancellationToken ct
    )
    {
        var c = e.Entity;
        if (e.Deleting())
        {
            ctx.Fail("FSSR-004", "A certificação de um documento não pode ser eliminada.");
            return;
        }
        if (e.Updating())
        {
            if (
                e.Changed(
                    nameof(DocumentCertification.DceSdcUid),
                    nameof(DocumentCertification.DceSerId),
                    nameof(DocumentCertification.DceNumber),
                    nameof(DocumentCertification.DceDocumentNo),
                    nameof(DocumentCertification.DceChainHash),
                    nameof(DocumentCertification.DcePreviousSdcUid)
                )
            )
                ctx.Fail(
                    "FSSR-004",
                    "A numeração e a cadeia de um documento emitido não podem ser alteradas."
                );
            var oldJws = e.Old<string?>(nameof(DocumentCertification.DceJwsSignature));
            if (!string.IsNullOrEmpty(oldJws) && c.DceJwsSignature != oldJws)
                ctx.Fail("FSSR-005", "A assinatura de um documento não pode ser substituída.");
            return;
        }
        if (!e.Inserting())
            return;
        var d = await ctx.Db.FindAsync<SalesDocument>([c.DceSdcUid], ct);
        var s = await ctx.Db.FindAsync<InvoiceSeries>([c.DceSerId], ct);
        if (d is null || s is null)
        {
            ctx.Fail("FSSR-004", "Documento ou série inexistente.");
            return;
        }
        if (s.SerStatus != "ACTIVE")
            ctx.Fail("FSSR-004", $"A série {s.SerCode} não está ativa ({s.SerStatus}).");
        if (s.SerDocType != d.SdcDocType)
            ctx.Fail("FSSR-004", $"A série {s.SerCode} não serve para {d.SdcDocType}.");
        if (s.SerDevId != d.SdcOriginDevId)
            ctx.Fail("FSSR-004", "A série pertence a outro dispositivo.");
        if (s.SerIsContingency != c.DceIsContingency)
            ctx.Fail(
                "FSSR-004",
                $"A série {s.SerCode}{(c.DceIsContingency ? " não é de contingência." : " é de contingência.")}"
            );
        var others = await ctx.ProjectedAsync(
            ctx.Db.DocumentCertification.Where(x => x.DceSerId == s.SerId && x.DceUid != c.DceUid),
            x => x.DceSerId == s.SerId && x.DceUid != c.DceUid,
            ct
        );
        var expected = (others.Select(x => (int?)x.DceNumber).Max() ?? s.SerFirstNo - 1) + 1;
        if (c.DceNumber != expected)
            ctx.Fail(
                "FSSR-004",
                $"Numeração fora de sequência na série {s.SerCode} (esperado {expected}, recebido {c.DceNumber})."
            );
        if (s.SerLastNo is { } last && c.DceNumber > last)
            ctx.Fail("FSSR-004", $"Série {s.SerCode} esgotada.");
        if (c.DceDocumentNo != $"{d.SdcDocType} {s.SerCode}/{c.DceNumber}")
            ctx.Fail("FSSR-004", $"Número de documento mal formado ({c.DceDocumentNo}).");
        if (d.SdcSystemEntryAt > ctx.Now.AddHours(0.17))
            ctx.Fail(
                "FSSR-004",
                "A data do documento está no futuro: acerte o relógio do dispositivo."
            );
    }
}
