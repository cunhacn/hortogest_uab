/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Ems;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Ems.Contracts;
using HortoGest.Platform.Security;
using Microsoft.EntityFrameworkCore;
using static HortoGest.Modules.Ems.Services.ExpenseService;

namespace HortoGest.Modules.Ems.Services;

/// <summary>
/// UC-EMS-07 — remunerações (ems.PAYROLL_RUN com as linhas e os descontos de vales como partes; EMS-RF-007/008): salários
/// mensais, quinhão por pesca (EMSR-007), INSS e IRT. As despesas do pagamento são pedidas ao <see cref="ExpenseService"/>
/// e aprovadas pelo <see cref="ApprovalService"/>; este serviço não escreve noutras classes (ADR-EMS-02).
/// </summary>
[UseCase("UC-EMS-07")]
[Owns(typeof(PayrollRun))]
[OwnsPart(typeof(PayrollItem), typeof(PayrollRun))]
[OwnsPart(typeof(PayrollAdvanceDeduction), typeof(PayrollRun))]
public sealed class PayrollService(
    HortoGestDbContext context,
    SystemParameters par,
    ExpenseService expenses,
    ApprovalService approvals,
    ExpensePaymentService payments,
    AdvanceService advances
) : OwnerService(context)
{
    private HortoGestDbContext db => Db;

    /// <summary>Tabela do IRT em vigor numa data (escalões em cêntimos, taxa em pontos base).</summary>
    public async Task<IReadOnlyList<IrtBracketSpec>> IrtTableAsync(
        DateOnly at,
        CancellationToken ct
    )
    {
        // tabela em falta: regra da gravação do processamento (PayrollRunRules, EMS-RF-007)
        var from = await db
            .IrtBracket.Where(b => b.ItbValidFrom <= at)
            .MaxAsync(b => (DateOnly?)b.ItbValidFrom, ct)
            ?? DateOnly.MinValue;
        return (
            await db
                .IrtBracket.AsNoTracking()
                .Where(b => b.ItbValidFrom == from)
                .OrderBy(b => b.ItbLowerAoa)
                .ToListAsync(ct)
        )
            .Select(b => new IrtBracketSpec(
                Cents(b.ItbLowerAoa),
                b.ItbUpperAoa is { } u ? Cents(u) : null,
                Cents(b.ItbFixedAoa),
                (int)Math.Round(b.ItbRatePct * 100, MidpointRounding.AwayFromZero),
                Cents(b.ItbExcessOverAoa)
            ))
            .ToList();
    }

    /// <summary>Vales ainda sem desconto até à data, por empregado e do mais antigo para o mais recente.</summary>
    private async Task<Dictionary<int, List<(Guid Uid, decimal Amount)>>> OpenAdvancesAsync(
        DateOnly until,
        CancellationToken ct
    ) =>
        (
            await db
                .EmployeeAdvance.AsNoTracking()
                .Where(a =>
                    !a.EadIsDeleted
                    && a.PayrollAdvanceDeduction == null
                    && a.EadAdvanceDate <= until
                )
                .OrderBy(a => a.EadAdvanceDate)
                .ThenBy(a => a.EadUid)
                .Select(a => new
                {
                    a.EadEmpId,
                    a.EadUid,
                    a.EadAmount,
                })
                .ToListAsync(ct)
        )
            .GroupBy(a => a.EadEmpId)
            .ToDictionary(g => g.Key, g => g.Select(a => (a.EadUid, a.EadAmount)).ToList());

    private static long OpenOf(Dictionary<int, List<(Guid Uid, decimal Amount)>> adv, int emp) =>
        adv.TryGetValue(emp, out var l) ? Cents(l.Sum(a => a.Amount)) : 0;

    private async Task<(decimal Emp, decimal Er)> InssAsync(CancellationToken ct) =>
        (
            await par.RequiredDecimalAsync("EMS_INSS_EMPLOYEE_PCT", "EMS-RF-007", ct),
            await par.RequiredDecimalAsync("EMS_INSS_EMPLOYER_PCT", "EMS-RF-007", ct)
        );

    // ------------------------------------------------------------------ salários mensais
    /// <summary>Processamento de salários do mês: o processamento e as suas linhas gravam-se juntos (ADR-055).</summary>
    public Task<int> CreateMonthlyAsync(MonthlyRunInput i, CancellationToken ct = default) =>
        InTransactionAsync(() => CreateMonthlyCoreAsync(i, ct), ct);

    private async Task<int> CreateMonthlyCoreAsync(MonthlyRunInput i, CancellationToken ct)
    {
        // duplicado, IRT e assalariados: regra da gravação (PayrollRunRules, EMS-RF-007)
        if (i.Month is < 1 or > 12 || i.Year is < 2000 or > 2100)
            throw Fail("EMS-RF-007", "Período inválido.");
        var start = new DateOnly(i.Year, i.Month, 1);
        var end = start.AddMonths(1).AddDays(-1);
        var run = new PayrollRun
        {
            PyrRunType = "MONTHLY_SALARY",
            PyrPeriodStart = start,
            PyrPeriodEnd = end,
            PyrStatus = "DRAFT",
        };
        db.PayrollRun.Add(run);
        await SaveAsync(ct);
        await ComputeMonthlyAsync(run, ct);
        return run.PyrId;
    }

    private async Task ComputeMonthlyAsync(PayrollRun run, CancellationToken ct)
    {
        var emps = await db
            .Employee.AsNoTracking()
            .Where(e =>
                e.EmpEpt.EptPayScheme == "MONTHLY_SALARY"
                && e.EmpBaseSalary > 0
                && e.EmpStatus != "TERMINATED"
                && e.EmpHireDate <= run.PyrPeriodEnd
                && (e.EmpTerminationDate == null || e.EmpTerminationDate >= run.PyrPeriodStart)
            )
            .OrderBy(e => e.EmpNumber)
            .Select(e => new { e.EmpId, e.EmpBaseSalary })
            .ToListAsync(ct);
        var table = await IrtTableAsync(run.PyrPeriodEnd, ct);
        var adv = await OpenAdvancesAsync(run.PyrPeriodEnd, ct);
        var (ie, er) = await InssAsync(ct);
        foreach (var e in emps)
            AddItem(
                run,
                e.EmpId,
                e.EmpBaseSalary,
                EmsRules.PayslipOf(Cents(e.EmpBaseSalary), OpenOf(adv, e.EmpId), table, ie, er),
                adv.GetValueOrDefault(e.EmpId)
            );
        await SaveAsync(ct);
    }

    /// <summary>
    /// Linha do processamento a partir do recibo de vencimento (cêntimos) e descontos dos vales, do mais antigo para o mais
    /// recente, até ao montante descontado (o último pode ser parcial).
    /// </summary>
    private void AddItem(
        PayrollRun run,
        int emp,
        decimal basis,
        Payslip p,
        List<(Guid Uid, decimal Amount)>? open
    )
    {
        var item = new PayrollItem
        {
            PyiPyrId = run.PyrId,
            PyiEmpId = emp,
            PyiBasis = basis,
            PyiGrossAmount = Kz(p.Gross),
            PyiInssEmployee = Kz(p.InssEmployee),
            PyiInssEmployer = Kz(p.InssEmployer),
            PyiTaxableAmount = Kz(p.Taxable),
            PyiIrtAmount = Kz(p.Irt),
            PyiNetAmount = Kz(p.Net),
        };
        var left = Kz(p.Advances);
        foreach (var (uid, amount) in open ?? [])
        {
            if (left <= 0)
                break;
            var take = Math.Min(left, amount);
            item.PayrollAdvanceDeduction.Add(
                new PayrollAdvanceDeduction { PadEadUid = uid, PadAmount = take }
            );
            left -= take;
        }
        db.PayrollItem.Add(item);
        run.PyrTotalGross += Kz(p.Gross);
        run.PyrTotalNet += Kz(p.Net);
        run.PyrTotalEmployerInss += Kz(p.InssEmployer);
    }

    // ------------------------------------------------------------------ quinhão por pesca (remuneração à parte, EMSR-007)
    /// <summary>Quinhão de uma pesca: o processamento e as suas linhas gravam-se juntos (ADR-055).</summary>
    public Task<(int Id, IReadOnlyList<string> Warnings)> CreateCatchShareAsync(
        CatchShareRunInput i,
        CancellationToken ct = default
    ) => InTransactionAsync(() => CreateCatchShareCoreAsync(i, ct), ct);

    private async Task<(int Id, IReadOnlyList<string> Warnings)> CreateCatchShareCoreAsync(
        CatchShareRunInput i,
        CancellationToken ct
    )
    {
        // pesca concluída, ainda não processada e com tripulantes à parte: regra da gravação (PayrollRunRules, EMS-RF-007)
        var f = await db
            .Fishing.AsNoTracking()
            .Include(x => x.FishingDeparture)
            .Include(x => x.FishingCompletion)
            .FirstOrDefaultAsync(x => x.FisUid == i.FishingUid, ct)
            ?? throw Missing("Pesca");
        var run = new PayrollRun
        {
            PyrRunType = "CATCH_SHARE",
            PyrFisUid = f.FisUid,
            PyrStatus = "DRAFT",
            PyrPeriodStart = DateOnly.FromDateTime(
                (
                    f.FishingDeparture != null
                        ? f.FishingDeparture.FdpActualDepartureAt
                        : f.FisPlannedDepartureAt
                ).AddHours(1)
            ),
            PyrPeriodEnd = DateOnly.FromDateTime(
                (
                    f.FishingCompletion != null
                        ? f.FishingCompletion.FcmActualReturnAt
                        : f.FisPlannedReturnAt
                ).AddHours(1)
            ),
        };
        db.PayrollRun.Add(run);
        await SaveAsync(ct);
        var warnings = await ComputeCatchShareAsync(run, ct);
        return (run.PyrId, warnings);
    }

    /// <summary>Receita líquida da pesca (FT/FR/ND − NC, válidos) e custos comuns da viagem (despesas aprovadas das categorias marcadas como comuns).</summary>
    public async Task<(long Revenue, long Common)> TripEconomicsAsync(
        Guid fis,
        CancellationToken ct
    )
    {
        // pesca do documento, do lote ou da reconciliação do lote (ADR-FSS-01: a reconciliação não altera documentos)
        var docs = await db
            .SalesDocument.AsNoTracking()
            .Where(d =>
                (
                    d.SdcFisUid == fis
                    || (
                        d.SdcFisUid == null
                        && d.SdcLndU != null
                        && (
                            d.SdcLndU.LndFisUid == fis
                            || (
                                d.SdcLndU.LndFisUid == null
                                && d.SdcLndU.LotReconciliation != null
                                && d.SdcLndU.LotReconciliation.LrcFisUid == fis
                            )
                        )
                    )
                )
                && d.StatusView!.DocStatus == "N"
                && d.SdcDocType != "RC"
            )
            .Select(d => new { d.SdcDocType, d.SdcNetTotal })
            .ToListAsync(ct);
        var revenue = docs.Sum(d => (d.SdcDocType == "NC" ? -1 : 1) * Cents(d.SdcNetTotal));
        var common = await db
            .VwExpenseCost.AsNoTracking()
            .Where(c =>
                c.ExpFisUid == fis
                && (c.ExpStatus == "APPROVED" || c.ExpStatus == "PAID")
                && db.ExpenseCategory.Any(x => x.ExcId == c.ExpExcId && x.ExcIsCommonTripCost)
            )
            .SumAsync(c => c.CostAoa, ct)
            ?? 0;
        return (revenue, Cents(common));
    }

    private async Task<IReadOnlyList<string>> ComputeCatchShareAsync(
        PayrollRun run,
        CancellationToken ct
    )
    {
        var fis = run.PyrFisUid!.Value;
        var warnings = new List<string>();
        var (revenue, common) = await TripEconomicsAsync(fis, ct);
        var pct = await par.DecimalAsync("EMS_CREW_SHARE_PERCENT", 40, ct);
        var pool = EmsRules.CrewSharePool(revenue, common, pct);
        if (revenue == 0)
            warnings.Add("A pesca ainda não tem vendas associadas: o quinhão é zero.");
        if (
            await db.Landing.AnyAsync(
                l => l.LndFisUid == fis && l.StatusView!.Status != "RECONCILED" && !l.LndIsDeleted,
                ct
            )
        )
            warnings.Add(
                "Há lotes desta pesca por reconciliar (FSS-RF-014): a receita pode ainda não estar completa."
            );
        if (
            await db.Expense.AnyAsync(
                e =>
                    e.ExpFisUid == fis
                    && (e.StatusView!.Status == "DRAFT" || e.StatusView.Status == "SUBMITTED"),
                ct
            )
        )
            warnings.Add("Há despesas da pesca por aprovar: não entram nos custos comuns.");
        // tripulantes presentes na largada (DEPARTURE_ATTENDANCE, ADR-FPS-06) com remuneração à parte; pontos da escala, do empregado ou da categoria
        var crew = await db
            .DepartureAttendance.AsNoTracking()
            .Where(a =>
                a.DatFdpU.FdpFisUid == fis
                && a.DatPresent
                && !a.DatIsDeleted
                && a.DatEmp.EmpEpt.EptPayScheme == "CATCH_SHARE"
            )
            .OrderBy(a => a.DatEmp.EmpNumber)
            .Select(a => new
            {
                FscEmpId = a.DatEmpId,
                Points = db.FishingCrew.Where(c =>
                        c.FscFisUid == fis && c.FscEmpId == a.DatEmpId && !c.FscIsDeleted
                    )
                    .Select(c => c.FscSharePoints)
                    .FirstOrDefault()
                    ?? a.DatEmp.EmpSharePoints
                    ?? a.DatEjc.EjcDefaultSharePoints,
            })
            .ToListAsync(ct);
        var shares =
            pool > 0
                ? EmsRules.CrewShareSplit(pool, crew.Select(c => c.Points).ToList())
                : new long[crew.Count];
        var table = await IrtTableAsync(run.PyrPeriodEnd, ct);
        var adv = await OpenAdvancesAsync(run.PyrPeriodEnd, ct);
        var (ie, er) = await InssAsync(ct);
        run.PyrNetRevenueAoa = Kz(revenue);
        run.PyrCommonCostsAoa = Kz(common);
        run.PyrCrewPercent = pct;
        run.PyrSharePoolAmount = Kz(pool);
        for (var k = 0; k < crew.Count; k++)
            AddItem(
                run,
                crew[k].FscEmpId,
                crew[k].Points,
                EmsRules.PayslipOf(shares[k], OpenOf(adv, crew[k].FscEmpId), table, ie, er),
                adv.GetValueOrDefault(crew[k].FscEmpId)
            );
        await SaveAsync(ct);
        return warnings;
    }

    /// <summary>Recalcula um processamento em rascunho (ex.: depois de aprovar despesas da viagem ou corrigir pontos).</summary>
    public async Task<IReadOnlyList<string>> RecalculateAsync(
        int id,
        CancellationToken ct = default
    )
    {
        var run = await db.PayrollRun.FirstOrDefaultAsync(r => r.PyrId == id, ct)
            ?? throw Missing("Processamento");
        if (run.PyrStatus != "DRAFT")
            throw Fail("EMS-RF-007", "Só processamentos em rascunho podem ser recalculados.");
        db.PayrollAdvanceDeduction.RemoveRange(
            await db.PayrollAdvanceDeduction.Where(d => d.PadPyi.PyiPyrId == id).ToListAsync(ct)
        );
        db.PayrollItem.RemoveRange(
            await db.PayrollItem.Where(p => p.PyiPyrId == id).ToListAsync(ct)
        );
        run.PyrTotalGross = 0;
        run.PyrTotalNet = 0;
        run.PyrTotalEmployerInss = 0;
        if (run.PyrRunType == "CATCH_SHARE")
            return await ComputeCatchShareAsync(run, ct);
        await ComputeMonthlyAsync(run, ct);
        return [];
    }

    // ------------------------------------------------------------------ aprovação e geração das despesas de pagamento
    /// <summary>
    /// Aprovação: despesas (ExpenseService), aprovações (ApprovalService), pagamento por compensação dos vales
    /// (ExpensePaymentService), novos vales (AdvanceService) e o processamento — tudo ou nada (ADR-055).
    /// </summary>
    public Task ApproveAsync(int id, Guid user, CancellationToken ct = default) =>
        InTransactionAsync(() => ApproveCoreAsync(id, user, ct), ct);

    private async Task ApproveCoreAsync(int id, Guid user, CancellationToken ct)
    {
        var run = await db
            .PayrollRun.Include(r => r.PayrollItem)
                .ThenInclude(i => i.PyiEmp)
            .Include(r => r.PayrollItem)
                .ThenInclude(i => i.PayrollAdvanceDeduction)
            .FirstOrDefaultAsync(r => r.PyrId == id, ct)
            ?? throw Missing("Processamento");
        // estado e segregação de funções (EMS-RF-007)
        var v = new List<RuleViolation>();
        if (run.PyrStatus != "DRAFT")
            v.Add(new("EMS-RF-007", "O processamento já foi aprovado ou anulado."));
        if (run.PyrCreatedBy == user)
            v.Add(
                new(
                    "EMS-RF-007",
                    "O processamento tem de ser aprovado por quem não o preparou (segregação de funções)."
                )
            );
        DomainException.ThrowIfAny(v);
        var catchShare = run.PyrRunType == "CATCH_SHARE";
        var category = await db
            .ExpenseCategory.Where(c => c.ExcCode == (catchShare ? "CREW_SHARE" : "CREW_SALARY"))
            .Select(c => c.ExcId)
            .FirstAsync(ct);
        int? vessel = catchShare
            ? await db
                .Fishing.Where(f => f.FisUid == run.PyrFisUid)
                .Select(f => (int?)f.FisVslId)
                .FirstAsync(ct)
            : null;
        var label = catchShare
            ? $"quinhão da pesca {await db.Fishing.Where(f => f.FisUid == run.PyrFisUid).Select(f => f.FisCode).FirstAsync(ct)}"
            : $"salário de {run.PyrPeriodStart:MM/yyyy}";
        var today = Today();
        var note = $"Processamento de remunerações n.º {run.PyrId} (aprovado nesse processamento).";
        // 1) despesas pedidas ao ExpenseService (já submetidas em nome de quem preparou) e aprovadas pelo ApprovalService;
        //    as alterações do processamento só se fazem depois, para cada serviço gravar apenas as suas classes
        async Task<Guid> Approved(string desc, decimal amount)
        {
            var uid = await expenses.CreateDraftAsync(
                new ExpenseInput(
                    category,
                    today,
                    desc,
                    amount,
                    0,
                    VesselId: vessel,
                    FishingUid: run.PyrFisUid,
                    SupplierDocType: "NONE",
                    Remarks: note
                ),
                "PAYROLL",
                submittedBy: run.PyrCreatedBy ?? user,
                ct: ct
            );
            await approvals.ApproveAutomaticAsync(uid, user, note, ct);
            return uid;
        }
        var itemExpenses = new Dictionary<int, Guid>();
        foreach (var it in run.PayrollItem.Where(i => i.PyiNetAmount > 0))
            itemExpenses[it.PyiId] = await Approved(
                $"{it.PyiEmp.EmpFullName} — {label}",
                it.PyiNetAmount
            );
        var statutory = run.PayrollItem.Sum(i =>
            i.PyiInssEmployee + i.PyiInssEmployer + i.PyiIrtAmount
        );
        if (statutory > 0)
            await Approved($"INSS (trabalhador + entidade) e IRT retido — {label}", statutory);
        var deductions = run.PayrollItem.SelectMany(i => i.PayrollAdvanceDeduction).ToList();
        var advanced = deductions.Sum(d => d.PadAmount);
        if (advanced > 0)
        {
            // 2) os vales já foram pagos na entrega: a despesa fica paga por compensação (meio NU)
            var uid = await Approved($"Adiantamentos (vales) descontados — {label}", advanced);
            await payments.PayAsync(
                uid,
                new PaymentInput(advanced, "NU", null, "Vales pagos na entrega"),
                user,
                ct
            );
            // 3) a parte dos vales que não coube no líquido passa para um novo vale (AdvanceService)
            var amounts = await db
                .EmployeeAdvance.AsNoTracking()
                .Where(a => deductions.Select(d => d.PadEadUid).Contains(a.EadUid))
                .ToDictionaryAsync(a => a.EadUid, a => a.EadAmount, ct);
            await advances.CarryOverAsync(
                deductions.Select(d => (d.PadEadUid, amounts[d.PadEadUid] - d.PadAmount)),
                ct
            );
        }
        // 4) o processamento
        foreach (var it in run.PayrollItem)
            if (itemExpenses.TryGetValue(it.PyiId, out var e))
                it.PyiExpUid = e;
        run.PyrStatus = "APPROVED";
        run.PyrApprovedBy = user;
        run.PyrApprovedAt = DateTime.UtcNow;
        Outbox.Publish(
            db,
            "EMS",
            "ems.payroll.approved.v1",
            new
            {
                pyrId = run.PyrId,
                type = run.PyrRunType,
                fisUid = run.PyrFisUid,
                totalGross = run.PyrTotalGross,
                totalNet = run.PyrTotalNet,
            }
        );
        await Notifications.NotifyRolesAsync(
            db,
            [Roles.Finance],
            "PAYROLL",
            "INFO",
            $"Remunerações aprovadas — {label}",
            $"Líquido a pagar {run.PyrTotalNet:N2} Kz.",
            "PAYROLL_RUN",
            run.PyrId.ToString(),
            ct: ct
        );
        await SaveAsync(ct);
    }

    /// <summary>Paga de uma vez os líquidos de todos os empregados do processamento (transferência ou numerário).</summary>
    /// <summary>Pagamento de todos os líquidos (ExpensePaymentService) e o processamento marcado como pago — tudo ou nada (ADR-055).</summary>
    public Task<int> PayAllAsync(
        int id,
        PayRunInput i,
        Guid user,
        CancellationToken ct = default
    ) => InTransactionAsync(() => PayAllCoreAsync(id, i, user, ct), ct);

    private async Task<int> PayAllCoreAsync(int id, PayRunInput i, Guid user, CancellationToken ct)
    {
        var run = await db
            .PayrollRun.Include(r => r.PayrollItem)
            .FirstOrDefaultAsync(r => r.PyrId == id, ct)
            ?? throw Missing("Processamento");
        if (run.PyrStatus != "APPROVED")
            throw Fail("EMSR-004", "Só processamentos aprovados podem ser pagos.");
        var n = 0;
        foreach (var it in run.PayrollItem.Where(x => x.PyiExpUid != null))
        {
            var cost = await db
                .VwExpenseCost.AsNoTracking()
                .FirstAsync(c => c.ExpUid == it.PyiExpUid, ct);
            var open = (cost.ExpGrossAmount ?? 0) - (cost.PaidAmount ?? 0);
            if (open <= 0)
                continue;
            await payments.PayAsync(
                it.PyiExpUid!.Value,
                new PaymentInput(
                    open,
                    i.Method,
                    i.BankAccountId,
                    i.Reference ?? $"Remunerações n.º {run.PyrId}"
                ),
                user,
                ct
            );
            n++;
        }
        run.PyrStatus = "PAID";
        await SaveAsync(ct);
        return n;
    }

    public async Task CancelAsync(int id, CancellationToken ct = default)
    {
        var run = await db.PayrollRun.FirstOrDefaultAsync(r => r.PyrId == id, ct)
            ?? throw Missing("Processamento");
        if (run.PyrStatus != "DRAFT")
            throw Fail("EMS-RF-007", "Só processamentos em rascunho podem ser anulados.");
        // os vales voltam a ficar por descontar
        db.PayrollAdvanceDeduction.RemoveRange(
            await db.PayrollAdvanceDeduction.Where(d => d.PadPyi.PyiPyrId == id).ToListAsync(ct)
        );
        run.PyrStatus = "CANCELLED";
        await SaveAsync(ct);
    }
}
