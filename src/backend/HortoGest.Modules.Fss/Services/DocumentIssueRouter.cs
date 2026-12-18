/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Modules.Fss.Contracts;

namespace HortoGest.Modules.Fss.Services;

/// <summary>
/// Entrega cada pedido de emissão ao serviço dono do subtipo (ADR-FSS-01): FR → <see cref="CashInvoiceService"/>,
/// FT → <see cref="CreditInvoiceService"/>, NC/ND → <see cref="AdjustmentNoteService"/>. Não grava nada.
/// </summary>
public sealed class DocumentIssueRouter(
    CashInvoiceService cash,
    CreditInvoiceService credit,
    AdjustmentNoteService notes
)
{
    public Task<(Guid Uid, bool Existed, IReadOnlyList<RuleViolation> Warnings)> IssueAsync(
        IssueRequest r,
        IssueContext ctx,
        CancellationToken ct = default
    ) =>
        (r.DocType ?? "").ToUpperInvariant() switch
        {
            "FR" => cash.IssueAsync(r, ctx, ct),
            "FT" => credit.IssueAsync(r, ctx, ct),
            "NC" or "ND" => notes.IssueAsync(r, ctx, ct),
            var t => throw new DomainException([
                new("FSS-RF-011", $"Tipo de documento {t} não suportado."),
            ]),
        };
}
