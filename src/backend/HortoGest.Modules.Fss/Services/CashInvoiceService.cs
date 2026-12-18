/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Ownership;

namespace HortoGest.Modules.Fss.Services;

/// <summary>UC-FSS-04 — Venda a pronto: fatura-recibo (FR) com os pagamentos (FSS-RF-003).</summary>
[UseCase("UC-FSS-04")]
[Owns(typeof(SalesDocument), Subtypes = "FR")]
[OwnsPart(typeof(SalesDocumentLine), typeof(SalesDocument))]
[OwnsPart(typeof(Payment), typeof(SalesDocument))]
[OwnsPart(typeof(PaymentAllocation), typeof(SalesDocument))]
public sealed class CashInvoiceService(
    HortoGestDbContext db,
    SystemParameters par,
    CertificationService certification
) : SalesDocumentService(db, par, certification)
{
    private static readonly IReadOnlySet<string> Supported = new HashSet<string> { "FR" };

    public override IReadOnlySet<string> Types => Supported;
}
