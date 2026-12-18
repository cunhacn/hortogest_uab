/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Ownership;

namespace HortoGest.Modules.Fss.Services;

/// <summary>UC-FSS-08a — Notas de crédito e de débito (NC/ND) que retificam faturas e faturas-recibo (FSSR-008, FSS-RF-012).</summary>
[UseCase("UC-FSS-08a")]
[Owns(typeof(SalesDocument), Subtypes = "NC")]
public sealed class AdjustmentNoteService(
    HortoGestDbContext db,
    SystemParameters par,
    CertificationService certification
) : SalesDocumentService(db, par, certification)
{
    private static readonly IReadOnlySet<string> Supported = new HashSet<string> { "NC", "ND" };

    public override IReadOnlySet<string> Types => Supported;
}
