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

/// <summary>
/// UC-EMS-08 — adiantamentos (vales) aos empregados (ems.EMPLOYEE_ADVANCE, EMS-RF-008). O desconto é registado pelo
/// processamento de remunerações (PAYROLL_ADVANCE_DEDUCTION) e o saldo é derivado (VW_ADVANCE_BALANCE, ADR-EMS-02).
/// </summary>
[UseCase("UC-EMS-08")]
[Owns(typeof(EmployeeAdvance))]
public sealed class AdvanceService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task<Guid> AdvanceAsync(AdvanceInput i, Guid user, CancellationToken ct = default)
    {
        // montante e empregado ativo: regra da gravação (EmployeeAdvanceRules, EMS-RF-008)
        int? pmt = i.Method is { Length: > 0 } m
            ? await Db
                .PaymentMethod.Where(x => x.PmtCode == m)
                .Select(x => (int?)x.PmtId)
                .FirstOrDefaultAsync(ct)
            : null;
        var a = new EmployeeAdvance
        {
            EadUid = Guid.CreateVersion7(),
            EadEmpId = i.EmployeeId,
            EadAdvanceDate = i.Date,
            EadAmount = i.Amount,
            EadReason = NullIfBlank(i.Reason),
            EadPmtId = pmt,
            EadRegisteredBy = user,
        };
        Db.EmployeeAdvance.Add(a);
        await SaveAsync(ct);
        return a.EadUid;
    }

    public async Task DeleteAdvanceAsync(Guid uid, CancellationToken ct = default)
    {
        var a = await Db.EmployeeAdvance.FirstOrDefaultAsync(x => x.EadUid == uid, ct)
            ?? throw Missing("Adiantamento");
        if (await Db.PayrollAdvanceDeduction.AnyAsync(d => d.PadEadUid == uid, ct))
            throw Fail("EMS-RF-008", "O adiantamento já foi descontado.");
        a.EadIsDeleted = true;
        await SaveAsync(ct);
    }

    /// <summary>
    /// A parte de um vale que não coube no líquido passa para um novo vale (com a mesma data), descontado num
    /// processamento seguinte: cada vale tem um só desconto (uq_payroll_advance_deduction_ead_uid).
    /// </summary>
    public async Task CarryOverAsync(
        IEnumerable<(Guid Advance, decimal Remainder)> remainders,
        CancellationToken ct = default
    )
    {
        var any = false;
        foreach (var (uid, rest) in remainders.Where(r => r.Remainder > 0))
        {
            var a = await Db.EmployeeAdvance.AsNoTracking().FirstAsync(x => x.EadUid == uid, ct);
            Db.EmployeeAdvance.Add(
                new EmployeeAdvance
                {
                    EadUid = Guid.CreateVersion7(),
                    EadEmpId = a.EadEmpId,
                    EadAdvanceDate = a.EadAdvanceDate,
                    EadAmount = rest,
                    EadReason = $"Saldo por descontar do vale de {a.EadAdvanceDate:dd/MM/yyyy}",
                    EadPmtId = a.EadPmtId,
                }
            );
            any = true;
        }
        if (any)
            await SaveAsync(ct);
    }
}
