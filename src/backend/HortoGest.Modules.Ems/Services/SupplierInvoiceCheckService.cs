/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Ems.Contracts;
using HortoGest.Modules.Fss.Agt;
using Microsoft.EntityFrameworkCore;
using static HortoGest.Modules.Ems.Services.ExpenseService;

namespace HortoGest.Modules.Ems.Services;

/// <summary>
/// UC-EMS-10 — validação da fatura do fornecedor no portal da AGT (ems.SUPPLIER_INVOICE_CHECK, EMS-RF-010): confirmação
/// ou rejeição e percentagem de IVA dedutível. Uma validação por despesa; repetir substitui o resultado.
/// </summary>
[UseCase("UC-EMS-10")]
[Owns(typeof(SupplierInvoiceCheck))]
public sealed class SupplierInvoiceCheckService(
    HortoGestDbContext db,
    SystemParameters par,
    IAgtClient agt
) : OwnerService(db)
{
    public async Task ValidateAsync(Guid uid, AgtValidationInput i, CancellationToken ct = default)
    {
        var e = await Db.Expense.AsNoTracking().FirstOrDefaultAsync(x => x.ExpUid == uid, ct)
            ?? throw Missing("Despesa");
        // EMS-RF-010: documento validável, ação e percentagem
        var v = new List<RuleViolation>();
        if (
            e.ExpSupplierDocType is not ("FT" or "FR")
            || string.IsNullOrEmpty(e.ExpSupplierDocNo)
            || string.IsNullOrEmpty(e.ExpSupplierTaxId)
        )
            v.Add(
                new(
                    "EMS-RF-010",
                    "Só faturas eletrónicas de fornecedores com NIF e número podem ser validadas na AGT."
                )
            );
        if (i.Action is not ("C" or "R"))
            v.Add(new("EMS-RF-010", "Ação inválida (C confirmar, R rejeitar)."));
        if (i.DeductibleTaxPct is < 0 or > 100)
            v.Add(new("EMS-RF-010", "Percentagem de IVA dedutível entre 0 e 100."));
        DomainException.ThrowIfAny(v);
        var req = new JsonObject
        {
            ["schemaVersion"] = "2.0",
            ["taxRegistrationNumber"] = await par.TextAsync("FSS_TAXPAYER_TAX_ID", "", ct),
            ["supplierTaxID"] = e.ExpSupplierTaxId,
            ["documentNo"] = e.ExpSupplierDocNo,
            ["action"] = i.Action,
            ["deductibleVATPercentage"] = i.Action == "C" ? i.DeductibleTaxPct ?? 100 : 0,
        };
        var r = await agt.ValidateDocumentAsync(req, ct);
        // resposta da AGT (sistema externo), não uma regra da HortoGest
        if (!r.Accepted)
            throw new DomainException(
                r.Errors.Select(x => new RuleViolation(
                        "EMS-RF-010",
                        $"AGT {x.Code}: {x.Description}"
                    ))
                    .DefaultIfEmpty(new("EMS-RF-010", $"AGT respondeu {r.HttpStatus}."))
                    .ToList()
            );
        var k = await Db.SupplierInvoiceCheck.FirstOrDefaultAsync(x => x.SicExpUid == uid, ct);
        if (k is null)
        {
            k = new SupplierInvoiceCheck { SicExpUid = uid };
            Db.SupplierInvoiceCheck.Add(k);
        }
        k.SicResult = i.Action == "C" ? "ACCEPTED" : "REJECTED";
        k.SicDeductibleTaxPct = i.Action == "C" ? i.DeductibleTaxPct ?? 100 : 0;
        k.SicValidatedAt = DateTime.UtcNow;
        k.SicResponse = Json(r.Raw);
        await SaveAsync(ct);
    }

    private static string? Json(string raw)
    {
        try
        {
            return string.IsNullOrWhiteSpace(raw) ? null : JsonNode.Parse(raw)?.ToJsonString();
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }
}
