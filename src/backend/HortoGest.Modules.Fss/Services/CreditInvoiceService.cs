/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Ownership;

namespace HortoGest.Modules.Fss.Services;

/// <summary>UC-FSS-05 — Venda a crédito: fatura (FT) com o vencimento pelo prazo do comprador e as regras de crédito (FSSR-001…003, 012).</summary>
[UseCase("UC-FSS-05")]
[Owns(typeof(SalesDocument), Subtypes = "FT")]
public sealed class CreditInvoiceService(
    HortoGestDbContext db,
    SystemParameters par,
    CertificationService certification
) : SalesDocumentService(db, par, certification)
{
    private static readonly IReadOnlySet<string> Supported = new HashSet<string> { "FT" };

    public override IReadOnlySet<string> Types => Supported;
}
