/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Platform.Rules;

/// <summary>PLT-RF-010: categorias de anexo.</summary>
public sealed class AttachmentRules : EntityRule<Attachment>
{
    public static readonly string[] Categories =
    [
        "PHOTO",
        "RECEIPT",
        "CERTIFICATE",
        "INVOICE_PDF",
        "OTHER",
        "SAFT",
    ];

    protected override ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<Attachment> e,
        CancellationToken ct
    )
    {
        if (
            e.State is EntityState.Added or EntityState.Modified
            && !Categories.Contains(e.Entity.AttCategory)
        )
            ctx.Fail("PLT-RF-010", "Categoria de anexo inválida.");
        return ValueTask.CompletedTask;
    }
}
