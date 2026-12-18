/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Ems;
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Rules;
using HortoGest.Modules.Ems.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Expense = HortoGest.Infrastructure.Data.Entities.Ems.Expense;

namespace HortoGest.Modules.Ems.Rules;

/// <summary>
/// Despesa: valores por omissão (documento, moeda, classe de custo, embarcação, centro de custo, câmbio, contravalor,
/// vencimento) e validações do registo, da submissão, da anulação e dos estados (EMS-RF-001/004/005, EMSR-001..006/009/010).
/// </summary>
public sealed class ExpenseRules : EntityRule<Expense>
{
    protected override async ValueTask DeriveAsync(
        RuleContext ctx,
        EntityEntry<Expense> e,
        CancellationToken ct
    )
    {
        if (!e.Writing())
            return;
        var x = e.Entity;
        var db = ctx.Db;
        // EMS-DEFAULTS (EMS-RF-001, 005)
        x.ExpSupplierDocType =
            !string.IsNullOrEmpty(x.ExpSupplierDocType) ? x.ExpSupplierDocType.ToUpperInvariant()
            : x.ExpCsuId is > 0 ? "FT"
            : "NONE";
        x.ExpCurCode = !string.IsNullOrEmpty(x.ExpCurCode)
            ? x.ExpCurCode.ToUpperInvariant()
            : "AOA";
        x.ExpUomCode = string.IsNullOrEmpty(x.ExpUomCode) ? null : x.ExpUomCode.ToUpperInvariant();
        if (x.ExpCostClass is not ("CAPEX" or "OPEX"))
            x.ExpCostClass = (
                await db.FindAsync<ExpenseCategory>([x.ExpExcId], ct)
            )?.ExcDefaultCostClass
                ?? "";
        // EMS-VESSEL: embarcação a partir da pesca, do evento ou da licença
        x.ExpVslId ??= (
            x.ExpFisUid is { } f ? (await db.FindAsync<Fishing>([f], ct))?.FisVslId : null
        )
            ?? (
                x.ExpVseUid is { } ev
                    ? (await db.FindAsync<VesselEvents>([ev], ct))?.VseVslId
                    : null
            )
            ?? (
                x.ExpVceId is { } c
                    ? (await db.FindAsync<VesselCertificate>([c], ct))?.VceVslId
                    : null
            );
        // EMS-CCT: o centro de custo da embarcação; sem embarcação, o centro ADMIN
        if (x.ExpCctId == 0)
        {
            var vsl = x.ExpVslId;
            var own = vsl is null
                ? null
                : (
                    await ctx.ProjectedAsync(
                        db.CostCenter.Where(cc => cc.CctVslId == vsl),
                        cc => cc.CctVslId == vsl,
                        ct
                    )
                )
                    .OrderBy(cc => cc.CctId)
                    .FirstOrDefault();
            x.ExpCctId = own?.CctId
                ?? await db
                    .CostCenter.Where(cc => cc.CctCode == "ADMIN")
                    .Select(cc => cc.CctId)
                    .FirstOrDefaultAsync(ct);
        }
        // EMSR-005: câmbio do BNA
        if (x.ExpExchangeRate <= 0)
            x.ExpExchangeRate = await EmsChecks.RateAsync(db, x.ExpCurCode, x.ExpExpenseDate, ct)
                ?? 0;
        // EMS-AMOUNTS: total e contravalor em kwanzas
        if (x.ExpExchangeRate > 0)
        {
            x.ExpGrossAmount = x.ExpNetAmount + x.ExpTaxAmount;
            x.ExpAmountAoa = EmsRules.AmountAoa(x.ExpNetAmount + x.ExpTaxAmount, x.ExpExchangeRate);
        }
        // EMS-DUE: vencimento pelo prazo do fornecedor e NIF do fornecedor
        if (
            e.Inserting()
            || e.Changed(nameof(Expense.ExpExpenseDate), nameof(Expense.ExpCsuId))
            || x.ExpDueDate is null
        )
        {
            var sup = x.ExpCsuId is { } s ? await db.FindAsync<CompanySupplier>([s], ct) : null;
            x.ExpDueDate = x.ExpExpenseDate.AddDays(sup?.CsuPaymentTermDays ?? 0);
            if (string.IsNullOrEmpty(x.ExpSupplierTaxId) && sup is not null)
                x.ExpSupplierTaxId = (await db.FindAsync<Company>([sup.CsuCpyId], ct))?.CpyTaxId;
        }
    }

    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<Expense> e,
        CancellationToken ct
    )
    {
        if (!e.Writing())
            return;
        var x = e.Entity;
        var db = ctx.Db;
        var cat = await db.FindAsync<ExpenseCategory>([x.ExpExcId], ct);
        if (cat is not { ExcIsActive: true })
            ctx.Fail("EMS-RF-005", "Categoria de despesa inválida.");
        // EMS-RF-001: dados do registo
        if (string.IsNullOrEmpty(x.ExpDescription))
            ctx.Fail("EMS-RF-001", "Indique a descrição.");
        if (x.ExpExpenseDate > DateOnly.FromDateTime(ctx.Now.AddHours(1)).AddDays(1))
            ctx.Fail("EMS-RF-001", "A data da despesa não pode ser futura.");
        if (x.ExpSupplierDocType is not ("FT" or "FR" or "RC" or "VD" or "NONE"))
            ctx.Fail("EMS-RF-001", "Tipo de documento do fornecedor inválido.");
        if (x.ExpFisUid is { } f)
        {
            var trip = await db.FindAsync<Fishing>([f], ct);
            if (trip is null)
                ctx.Fail("EMS-RF-001", "Pesca inexistente.");
            else if (trip.FisVslId != x.ExpVslId)
                ctx.Fail("EMS-RF-001", "A pesca é de outra embarcação.");
        }
        if (x.ExpNetAmount < 0 || x.ExpTaxAmount < 0)
            ctx.Fail("EMSR-001", "Os valores não podem ser negativos.");
        // EMSR-010: evento e licença da embarcação
        if (x.ExpVseUid is { } vse)
        {
            var ev = await db.FindAsync<VesselEvents>([vse], ct);
            if (ev is null)
                ctx.Fail("EMSR-010", "Evento da embarcação inexistente.");
            else if (ev.VseVslId != x.ExpVslId)
                ctx.Fail("EMSR-010", "O evento é de outra embarcação.");
        }
        if (x.ExpVceId is { } vce && await db.FindAsync<VesselCertificate>([vce], ct) is null)
            ctx.Fail("EMSR-010", "Licença/certificado inexistente.");
        // EMS-RF-004: fornecedor ativo
        if (
            x.ExpCsuId is { } csu
            && (await db.FindAsync<CompanySupplier>([csu], ct))?.CsuIsActive != true
        )
            ctx.Fail("EMS-RF-004", "Fornecedor inexistente ou inativo.");
        if (x.ExpExchangeRate <= 0)
            ctx.Fail(
                "EMSR-005",
                $"Sem taxa de câmbio {x.ExpCurCode}/AOA do BNA até {x.ExpExpenseDate:dd/MM/yyyy}: registe-a nas tabelas de apoio."
            );
        if (x.ExpReceiptAttUid is { } att && await db.FindAsync<Attachment>([att], ct) is null)
            ctx.Fail("EMS-RECEIPT", "Comprovativo inexistente — carregue o ficheiro novamente.");

        // estado antes desta gravação (derivado, VW_EXPENSE_STATUS)
        var old = e.Updating() ? await EmsChecks.StatusAsync(db, x.ExpUid, ct) : null;
        var submitting =
            x.ExpSubmittedAt is not null
            && (e.Inserting() || e.Old<DateTime?>(nameof(Expense.ExpSubmittedAt)) is null);
        // EMS-SUBMIT: condições para submeter (EMSR-001, 003, 006, 010); as despesas das remunerações são aprovadas no processamento
        if (submitting && x.ExpOrigin != "PAYROLL")
        {
            if (x.ExpGrossAmount <= 0)
                ctx.Fail("EMSR-001", "O valor tem de ser positivo.");
            if (cat is not null)
            {
                if (cat.ExcRequiresReceipt && x.ExpReceiptAttUid is null)
                    ctx.Fail("EMSR-001", "Junte o comprovativo (fotografia ou PDF).");
                if (cat.ExcRequiresVessel && x.ExpVslId is null)
                    ctx.Fail("EMSR-001", $"A categoria {cat.ExcName} exige embarcação.");
                if (cat.ExcRequiresFishing && x.ExpFisUid is null)
                    ctx.Fail("EMSR-001", $"A categoria {cat.ExcName} exige pesca.");
                if (
                    cat.ExcCode == "FUEL"
                    && (!(x.ExpQuantity > 0) || x.ExpUomCode != "LTR" || x.ExpVslId is null)
                )
                    ctx.Fail("EMSR-006", "Combustível exige quantidade em litros e embarcação.");
                if (cat.ExcCode == "MAINT" && x.ExpVseUid is null)
                    ctx.Fail(
                        "EMSR-010",
                        "Despesas de manutenção ligam-se ao evento da embarcação."
                    );
                if (cat.ExcCode == "LICENSE" && x.ExpVceId is null)
                    ctx.Fail(
                        "EMSR-010",
                        "Despesas de licenças ligam-se à licença/certificado da embarcação."
                    );
            }
            if (x.ExpSupplierDocType is "FT" or "FR" && string.IsNullOrEmpty(x.ExpSupplierDocNo))
                ctx.Fail("EMS-RF-001", "Indique o número da fatura do fornecedor.");
            if ((await EmsChecks.LevelsAsync(db, x.ExpAmountAoa, x.ExpExcId, ct)).Count == 0)
                ctx.Fail(
                    "EMSR-003",
                    "Nenhuma regra de aprovação abrange esta despesa — reveja a configuração."
                );
        }
        if (e.Updating())
        {
            // EMS-CANCEL: sem pagamentos nem remunerações (EMSR-004, EMS-RF-007)
            if (
                x.ExpCancelledAt is not null
                && e.Old<DateTime?>(nameof(Expense.ExpCancelledAt)) is null
            )
            {
                var uid = x.ExpUid;
                if (
                    await db.ExpensePayment.AnyAsync(p => p.EpyExpUid == uid && !p.EpyIsDeleted, ct)
                )
                    ctx.Fail("EMSR-004", "A despesa tem pagamentos registados.");
                if (await db.PayrollItem.AnyAsync(p => p.PyiExpUid == uid, ct))
                    ctx.Fail(
                        "EMS-RF-007",
                        "Despesa gerada por um processamento de remunerações — anule o processamento."
                    );
                if (string.IsNullOrWhiteSpace(x.ExpCancelReason))
                    ctx.Fail("EMS-RF-002", "Indique o motivo da anulação.");
            }
            // EMSR-004: estados finais
            if (old is EmsRules.Paid or EmsRules.Cancelled)
                ctx.Fail(
                    "EMSR-004",
                    $"A despesa {e.Old<string>(nameof(Expense.ExpCode))} está em estado final ({old})."
                );
            // EMSR-002: valores fixos depois de submeter
            else if (
                old is EmsRules.Submitted or EmsRules.Approved
                && e.Changed(
                    nameof(Expense.ExpNetAmount),
                    nameof(Expense.ExpTaxAmount),
                    nameof(Expense.ExpAmountAoa),
                    nameof(Expense.ExpExcId),
                    nameof(Expense.ExpCctId),
                    nameof(Expense.ExpCurCode)
                )
            )
                ctx.Fail(
                    "EMSR-002",
                    $"A despesa {e.Old<string>(nameof(Expense.ExpCode))} já foi submetida — volte a rascunho para alterar valores."
                );
        }
        // EMSR-009: documento do fornecedor único
        if (
            !string.IsNullOrEmpty(x.ExpSupplierDocNo)
            && x.ExpCsuId is { } sup
            && x.ExpCancelledAt is null
            && !x.ExpIsDeleted
            && e.Changed(nameof(Expense.ExpSupplierDocNo), nameof(Expense.ExpCsuId))
        )
        {
            var (uid, doc) = (x.ExpUid, x.ExpSupplierDocNo);
            var dup = await ctx.ProjectedAsync(
                db.Expense.Where(o =>
                    o.ExpUid != uid
                    && o.ExpCsuId == sup
                    && o.ExpSupplierDocNo == doc
                    && o.ExpCancelledAt == null
                    && !o.ExpIsDeleted
                ),
                o =>
                    o.ExpUid != uid
                    && o.ExpCsuId == sup
                    && o.ExpSupplierDocNo == doc
                    && o.ExpCancelledAt == null
                    && !o.ExpIsDeleted,
                ct
            );
            if (dup.Count > 0)
                ctx.Fail(
                    "EMSR-009",
                    "Já existe uma despesa com o mesmo fornecedor e número de documento."
                );
        }
    }
}
