/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Ems.Contracts;
using Microsoft.EntityFrameworkCore;
using static HortoGest.Modules.Ems.Services.ExpenseService;

namespace HortoGest.Modules.Ems.Services;

/// <summary>UC-EMS-03 — pagamentos de despesas aprovadas (ems.EXPENSE_PAYMENT, EMS-RF-003, EMSR-004). A despesa fica paga pelo estado derivado.</summary>
[UseCase("UC-EMS-03")]
[Owns(typeof(ExpensePayment))]
public sealed class ExpensePaymentService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task<Guid> PayAsync(
        Guid uid,
        PaymentInput i,
        Guid user,
        CancellationToken ct = default
    )
    {
        if (!await Db.Expense.AsNoTracking().AnyAsync(x => x.ExpUid == uid, ct))
            throw Missing("Despesa");
        // valor, meio de pagamento, referência, estado e total pago: regras da gravação (ExpensePaymentRules, EMS-RF-003, EMSR-004)
        var pmtId = await Db
            .PaymentMethod.AsNoTracking()
            .Where(x => x.PmtCode == i.Method)
            .Select(x => (int?)x.PmtId)
            .FirstOrDefaultAsync(ct)
            ?? 0;
        var p = new ExpensePayment
        {
            EpyUid = Guid.CreateVersion7(),
            EpyExpUid = uid,
            EpyPaidAt = (i.PaidAt ?? DateTime.UtcNow).ToUniversalTime(),
            EpyAmount = i.Amount,
            EpyPmtId = pmtId,
            EpyFromBkaId = i.BankAccountId,
            EpyReference = NullIfBlank(i.Reference),
            EpyPaidBy = user,
        };
        Db.ExpensePayment.Add(p);
        await SaveAsync(ct);
        return p.EpyUid;
    }
}
