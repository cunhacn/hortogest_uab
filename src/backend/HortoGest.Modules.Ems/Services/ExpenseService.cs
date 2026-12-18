/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Ems;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Ems.Contracts;
using HortoGest.Modules.Ems.Rules;
using HortoGest.Platform.Security;
using Microsoft.EntityFrameworkCore;
using Expense = HortoGest.Infrastructure.Data.Entities.Ems.Expense;

namespace HortoGest.Modules.Ems.Services;

/// <summary>
/// UC-EMS-01 — registo da despesa (ems.EXPENSE, EMS-RF-001/002): rascunho, submissão, retirada e anulação. É o único
/// serviço que cria despesas (manuais, móveis, sugeridas pelo FPS, recorrentes e das remunerações, ADR-EMS-02). A
/// aprovação, o pagamento e a validação AGT têm serviços próprios; o estado é derivado (VW_EXPENSE_STATUS, ADR-EMS-01).
/// </summary>
[UseCase("UC-EMS-01")]
[Owns(typeof(Expense))]
public sealed class ExpenseService(HortoGestDbContext db, CostCenterService costCenters)
    : OwnerService(db)
{
    public static DomainException Fail(string rule, string message) =>
        new([new RuleViolation(rule, message)]);

    public static NotFoundException Missing(string what) => new($"{what} inexistente.");

    public static long Cents(decimal kz) =>
        (long)Math.Round(kz * 100m, MidpointRounding.AwayFromZero);

    public static decimal Kz(long cents) => cents / 100m;

    public static DateOnly Today() => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(1)); // Luanda (UTC+1)

    internal static bool Finance(IReadOnlySet<string> roles) =>
        roles.Contains(Roles.Finance) || roles.Contains(Roles.Management);

    private static void Check(List<RuleViolation> v) => DomainException.ThrowIfAny(v);

    // ------------------------------------------------------------------ registo (rascunho)
    /// <summary>Despesa registada no portal ou na aplicação móvel (origem MANUAL ou MOBILE).</summary>
    public Task<Guid> CreateAsync(ExpenseInput i, Guid? user, CancellationToken ct = default) =>
        CreateDraftAsync(i, i.Origin is "MOBILE" ? "MOBILE" : "MANUAL", ct: ct);

    /// <summary>
    /// Rascunho com a origem indicada: sugestões do FPS (EVENT, LICENSE, SUPPORT_BOAT), despesas recorrentes (RECURRING)
    /// e remunerações (PAYROLL, já submetidas em nome de quem preparou o processamento).
    /// </summary>
    public async Task<Guid> CreateDraftAsync(
        ExpenseInput i,
        string origin,
        int? recurringId = null,
        Guid? supportBoat = null,
        Guid? submittedBy = null,
        CancellationToken ct = default
    )
    {
        if (
            i.Uid is { } existing
            && await Db.Expense.AsNoTracking().AnyAsync(e => e.ExpUid == existing, ct)
        )
            return existing; // reenvio idempotente (PWA offline)
        if (i.CostCenterId is null && i.VesselId is { } vsl)
            await costCenters.EnsureVesselAsync(vsl, ct);
        var e = new Expense
        {
            ExpUid = i.Uid ?? Guid.CreateVersion7(),
            ExpCode = await NextCodeAsync(i.ExpenseDate, ct),
            ExpOrigin = origin,
            ExpRecurringRexId = recurringId,
            ExpFsbUid = supportBoat,
        };
        await ApplyAsync(e, i, ct);
        if (submittedBy is not null)
        {
            e.ExpSubmittedBy = submittedBy;
            e.ExpSubmittedAt = DateTime.UtcNow;
            e.ExpSubmissionRound = 1;
        }
        Db.Expense.Add(e);
        await LinkReceiptAsync(e, ct);
        await SaveAsync(ct);
        return e.ExpUid;
    }

    public async Task UpdateAsync(
        Guid uid,
        ExpenseInput i,
        int? ifMatch,
        Guid? user,
        IReadOnlySet<string> roles,
        CancellationToken ct = default
    )
    {
        var e = await Db.Expense.FirstOrDefaultAsync(x => x.ExpUid == uid, ct)
            ?? throw Missing("Despesa");
        var status = await EmsChecks.StatusAsync(Db, uid, ct);
        // EMSR-002: quem registou (ou o Financeiro) altera, só em rascunho ou rejeitada
        var v = new List<RuleViolation>();
        if (e.ExpCreatedBy != user && !Finance(roles))
            v.Add(new("EMSR-002", "Só quem registou a despesa (ou o Financeiro) a pode alterar."));
        if (status is not (EmsRules.Draft or EmsRules.Rejected))
            v.Add(new("EMSR-002", "Só despesas em rascunho ou rejeitadas podem ser alteradas."));
        Check(v);
        if (ifMatch is { } rv)
            Db.Entry(e).Property(x => x.ExpRowVersion).OriginalValue = rv;
        if (status == EmsRules.Rejected)
            BackToDraft(e);
        await ApplyAsync(e, i, ct);
        await LinkReceiptAsync(e, ct);
        await SaveAsync(ct);
    }

    /// <summary>
    /// Passa os dados do pedido para o registo. Os valores por omissão (embarcação, centro de custo, câmbio, contravalor, classe
    /// de custo, vencimento, NIF do fornecedor) e as validações são regras da gravação (<see cref="ExpenseRules"/>).
    /// </summary>
    private static Task ApplyAsync(Expense e, ExpenseInput i, CancellationToken ct)
    {
        e.ExpExcId = i.CategoryId;
        e.ExpCctId = i.CostCenterId ?? 0;
        e.ExpVslId = i.VesselId;
        e.ExpFisUid = i.FishingUid;
        e.ExpVseUid = i.EventUid;
        e.ExpVceId = i.CertificateId;
        e.ExpCsuId = i.SupplierId;
        e.ExpSupplierDocType = NullIfBlank(i.SupplierDocType) ?? "";
        e.ExpSupplierDocNo = NullIfBlank(i.SupplierDocNo);
        e.ExpSupplierTaxId = NullIfBlank(i.SupplierTaxId);
        e.ExpExpenseDate = i.ExpenseDate;
        e.ExpDescription = i.Description?.Trim() ?? "";
        e.ExpQuantity = i.Quantity;
        e.ExpUomCode = NullIfBlank(i.UomCode);
        e.ExpNetAmount = i.NetAmount;
        e.ExpTaxAmount = i.TaxAmount;
        e.ExpCurCode = NullIfBlank(i.Currency) ?? "";
        e.ExpExchangeRate = i.ExchangeRate ?? 0;
        e.ExpCostClass = NullIfBlank(i.CostClass) ?? "";
        e.ExpDueDate = null;
        e.ExpReceiptAttUid = i.ReceiptUid;
        e.ExpRemarks = NullIfBlank(i.Remarks);
        return Task.CompletedTask;
    }

    private async Task LinkReceiptAsync(Expense e, CancellationToken ct)
    {
        // comprovativo inexistente: regra EMS-RECEIPT (ExpenseRules)
        if (
            e.ExpReceiptAttUid is not { } a
            || await Db.Attachment.FirstOrDefaultAsync(x => x.AttUid == a, ct) is not { } att
        )
            return;
        att.AttEntityName = "EXPENSE";
        att.AttEntityKey = e.ExpUid.ToString();
        att.AttCategory = att.AttCategory is "OTHER" or "PHOTO" ? "RECEIPT" : att.AttCategory;
    }

    public async Task<decimal?> RateAsync(string cur, DateOnly date, CancellationToken ct) =>
        await Db
            .ExchangeRate.AsNoTracking()
            .Where(r =>
                r.ExrFromCurCode == cur
                && r.ExrToCurCode == "AOA"
                && r.ExrRateDate <= date
                && r.ExrRateDate >= date.AddDays(-7)
            )
            .OrderByDescending(r => r.ExrRateDate)
            .Select(r => (decimal?)r.ExrRate)
            .FirstOrDefaultAsync(ct);

    public async Task<string> NextCodeAsync(DateOnly date, CancellationToken ct)
    {
        var prefix = $"DP-{date.Year}-";
        var last = await Db
            .Expense.Where(e => e.ExpCode.StartsWith(prefix))
            .Select(e => e.ExpCode)
            .OrderByDescending(c => c)
            .FirstOrDefaultAsync(ct);
        var n = last is null ? 0 : int.Parse(last[prefix.Length..]);
        var pending = Db
            .ChangeTracker.Entries<Expense>()
            .Count(x => x.State == EntityState.Added && x.Entity.ExpCode.StartsWith(prefix));
        return $"{prefix}{n + 1 + pending:D5}";
    }

    // ------------------------------------------------------------------ submissão, retirada e anulação (EMSR-001/002/004)
    public async Task SubmitAsync(Guid uid, Guid user, CancellationToken ct = default)
    {
        // as condições de submissão (EMSR-001/003/006/010) validam-se na gravação (ExpenseRules)
        var e = await Db.Expense.FirstOrDefaultAsync(x => x.ExpUid == uid, ct)
            ?? throw Missing("Despesa");
        var status = await EmsChecks.StatusAsync(Db, uid, ct);
        if (status is not (EmsRules.Draft or EmsRules.Rejected))
            throw Fail("EMS-STATE", $"Não é possível submeter uma despesa no estado {status}.");
        var levels = await EmsChecks.LevelsAsync(Db, e.ExpAmountAoa, e.ExpExcId, ct);
        e.ExpSubmittedBy = user;
        e.ExpSubmittedAt = DateTime.UtcNow;
        e.ExpSubmissionRound++;
        if (levels.Count > 0)
            await Notifications.NotifyRolesAsync(
                Db,
                [levels[0].Role],
                "EXPENSE_APPROVAL",
                "INFO",
                $"Despesa {e.ExpCode} por aprovar",
                $"{e.ExpDescription} — {e.ExpAmountAoa:N2} Kz (nível 1 de {levels.Count}).",
                "EXPENSE",
                e.ExpUid.ToString(),
                e.ExpVslId,
                ct
            );
        await SaveAsync(ct);
    }

    /// <summary>A despesa volta a rascunho: a ronda de aprovação seguinte começa na próxima submissão.</summary>
    private static void BackToDraft(Expense e)
    {
        e.ExpSubmittedBy = null;
        e.ExpSubmittedAt = null;
    }

    /// <summary>Volta a rascunho: quem submeteu retira a despesa, ou uma despesa rejeitada é reaberta para correção.</summary>
    public async Task ReopenAsync(
        Guid uid,
        Guid user,
        IReadOnlySet<string> roles,
        CancellationToken ct = default
    )
    {
        var e = await Db.Expense.FirstOrDefaultAsync(x => x.ExpUid == uid, ct)
            ?? throw Missing("Despesa");
        var status = await EmsChecks.StatusAsync(Db, uid, ct);
        var v = new List<RuleViolation>();
        if (status == EmsRules.Submitted && e.ExpSubmittedBy != user && !Finance(roles))
            v.Add(
                new(
                    "EMSR-002",
                    "Só quem submeteu (ou o Financeiro) pode retirar a despesa da aprovação."
                )
            );
        if (status is not (EmsRules.Submitted or EmsRules.Rejected))
            v.Add(new("EMS-STATE", "Só despesas submetidas ou rejeitadas voltam a rascunho."));
        Check(v);
        BackToDraft(e);
        await SaveAsync(ct);
    }

    public async Task CancelAsync(
        Guid uid,
        string reason,
        Guid? user,
        IReadOnlySet<string> roles,
        CancellationToken ct = default
    )
    {
        // pagamentos e remunerações: regra EMS-CANCEL (ExpenseRules)
        var e = await Db.Expense.FirstOrDefaultAsync(x => x.ExpUid == uid, ct)
            ?? throw Missing("Despesa");
        var status = await EmsChecks.StatusAsync(Db, uid, ct);
        var v = new List<RuleViolation>();
        if (
            !Finance(roles)
            && !(e.ExpCreatedBy == user && status is EmsRules.Draft or EmsRules.Rejected)
        )
            v.Add(new("EMS-RF-002", "Só o Financeiro anula despesas submetidas ou aprovadas."));
        if (string.IsNullOrWhiteSpace(reason))
            v.Add(new("EMS-RF-002", "Indique o motivo da anulação."));
        if (status is EmsRules.Paid or EmsRules.Cancelled)
            v.Add(new("EMSR-004", "A despesa já está paga ou anulada."));
        Check(v);
        e.ExpCancelledAt = DateTime.UtcNow;
        e.ExpCancelReason = reason.Trim();
        await SaveAsync(ct);
    }

    internal static string? NullIfBlank(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
