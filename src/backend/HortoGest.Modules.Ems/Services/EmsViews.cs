/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Ems.Services;

/// <summary>Projeções de leitura do EMS (web e testes).</summary>
public static class EmsViews
{
    public static async Task<object?> ExpenseAsync(
        HortoGestDbContext db,
        ApprovalService svc,
        Guid uid,
        Guid? user,
        IReadOnlySet<string> roles,
        CancellationToken ct = default
    )
    {
        var e = await db
            .Expense.AsNoTracking()
            .Where(x => x.ExpUid == uid)
            .Select(x => new
            {
                uid = x.ExpUid,
                code = x.ExpCode,
                status = x.StatusView!.Status,
                origin = x.ExpOrigin,
                categoryId = x.ExpExcId,
                category = x.ExpExc.ExcName,
                categoryCode = x.ExpExc.ExcCode,
                pgcAccount = x.ExpExc.ExcPgcAccount,
                costCenterId = x.ExpCctId,
                costCenter = x.ExpCct.CctName,
                vesselId = x.ExpVslId,
                vessel = x.ExpVsl != null ? x.ExpVsl.VslName : null,
                fishingUid = x.ExpFisUid,
                fishingCode = x.ExpFisU != null ? x.ExpFisU.FisCode : null,
                eventUid = x.ExpVseUid,
                eventDescription = x.ExpVseU != null ? x.ExpVseU.VseDescription : null,
                certificateId = x.ExpVceId,
                certificate = x.ExpVce != null ? x.ExpVce.VceNumber : null,
                supplierId = x.ExpCsuId,
                supplier = x.ExpCsu != null ? x.ExpCsu.CsuCpy.CpyName : null,
                supplierDocType = x.ExpSupplierDocType,
                supplierDocNo = x.ExpSupplierDocNo,
                supplierTaxId = x.ExpSupplierTaxId,
                expenseDate = x.ExpExpenseDate,
                description = x.ExpDescription,
                quantity = x.ExpQuantity,
                uomCode = x.ExpUomCode,
                netAmount = x.ExpNetAmount,
                taxAmount = x.ExpTaxAmount,
                grossAmount = x.ExpGrossAmount,
                currency = x.ExpCurCode,
                exchangeRate = x.ExpExchangeRate,
                amountAoa = x.ExpAmountAoa,
                costClass = x.ExpCostClass,
                dueDate = x.ExpDueDate,
                receiptUid = x.ExpReceiptAttUid,
                receiptMime = x.ExpReceiptAttU != null ? x.ExpReceiptAttU.AttMimeType : null,
                submittedBy = x.ExpSubmittedByNavigation != null
                    ? x.ExpSubmittedByNavigation.UsrDisplayName
                    : null,
                submittedById = x.ExpSubmittedBy,
                submittedAt = x.ExpSubmittedAt,
                approvedBy = db
                    .AppUser.Where(u => u.UsrId == x.StatusView!.DecidedBy)
                    .Select(u => u.UsrDisplayName)
                    .FirstOrDefault(),
                approvedAt = x.StatusView!.DecidedAt,
                rejectionReason = x.StatusView.RejectionReason,
                agtValidation = x.StatusView.AgtResult == null
                    ? null
                    : (char?)(x.StatusView.AgtResult == "ACCEPTED" ? 'C' : 'R'),
                agtResult = x.StatusView.AgtResult,
                agtValidatedAt = x.StatusView.AgtValidatedAt,
                deductibleTaxPct = x.StatusView.DeductibleTaxPct,
                remarks = x.ExpRemarks,
                round = x.ExpSubmissionRound,
                levelDone = x.StatusView.ApprovalLevelDone,
                cancelledAt = x.ExpCancelledAt,
                cancelReason = x.ExpCancelReason,
                createdBy = x.ExpCreatedBy,
                createdAt = x.ExpCreatedAt,
                rowVersion = x.ExpRowVersion,
                approvals = x
                    .ExpenseApproval.OrderBy(a => a.EapId)
                    .Select(a => new
                    {
                        round = a.EapRound,
                        level = a.EapLevel,
                        role = a.EapRole,
                        decision = a.EapDecision,
                        user = a.EapUsr.UsrDisplayName,
                        at = a.EapDecidedAt,
                        comment = a.EapComment,
                    })
                    .ToList(),
                payments = x
                    .ExpensePayment.Where(p => !p.EpyIsDeleted)
                    .OrderBy(p => p.EpyPaidAt)
                    .Select(p => new
                    {
                        uid = p.EpyUid,
                        paidAt = p.EpyPaidAt,
                        amount = p.EpyAmount,
                        method = p.EpyPmt.PmtName,
                        reference = p.EpyReference,
                        account = p.EpyFromBka != null ? p.EpyFromBka.BkaIban : null,
                        paidBy = p.EpyPaidByNavigation != null
                            ? p.EpyPaidByNavigation.UsrDisplayName
                            : null,
                    })
                    .ToList(),
                payroll = x.PayrollItem.Select(p => new { runId = p.PyiPyrId }).FirstOrDefault(),
            })
            .FirstOrDefaultAsync(ct);
        if (e is null)
            return null;
        var entity = await db.Expense.AsNoTracking().FirstAsync(x => x.ExpUid == uid, ct);
        var levels = await svc.RequiredAsync(entity, ct);
        var paid = e.payments.Sum(p => p.amount);
        var next = e.status == "SUBMITTED" ? levels.ElementAtOrDefault(e.levelDone) : default;
        var decidedThisRound =
            user is not null
            && await db.ExpenseApproval.AnyAsync(
                a => a.EapExpUid == uid && a.EapRound == e.round && a.EapUsrId == user,
                ct
            );
        var cost = await db
            .VwExpenseCost.AsNoTracking()
            .Where(c => c.ExpUid == uid)
            .Select(c => new { c.CostAoa, c.DeductibleVatAoa })
            .FirstOrDefaultAsync(ct);
        return new
        {
            expense = e,
            levels = levels.Select(l => new { level = l.Level, role = l.Role }),
            nextLevel = next == default ? null : new { level = next.Level, role = next.Role },
            canDecide = next != default
                && user is not null
                && user != e.submittedById
                && roles.Contains(next.Role)
                && !decidedThisRound,
            paid,
            open = e.grossAmount - paid,
            costAoa = cost?.CostAoa,
            deductibleVatAoa = cost?.DeductibleVatAoa,
        };
    }
}
