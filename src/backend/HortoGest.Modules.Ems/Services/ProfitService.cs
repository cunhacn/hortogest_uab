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
/// UC-EMS-09 — apuramento por embarcação e período e distribuição pelos sócios (ems.PROFIT_DISTRIBUTION com as parcelas
/// como parte; EMS-RF-009, EMSR-008, FPS-RF-004).
/// </summary>
[UseCase("UC-EMS-09")]
[Owns(typeof(ProfitDistribution))]
[OwnsPart(typeof(ProfitDistributionShare), typeof(ProfitDistribution))]
public sealed class ProfitService(HortoGestDbContext context) : OwnerService(context)
{
    private HortoGestDbContext db => Db;

    /// <summary>Receitas = vendas líquidas (FT/FR/ND − NC) das pescas (ou lotes) da embarcação; despesas = custo líquido de IVA dedutível do centro de custo da embarcação.</summary>
    public async Task<DistributionPreview> PreviewAsync(
        DistributionInput i,
        CancellationToken ct = default
    )
    {
        var v = new List<RuleViolation>();
        if (i.PeriodEnd < i.PeriodStart)
            v.Add(new("EMS-RF-009", "O fim do período é anterior ao início."));
        if (i.RetainedAmount < 0)
            v.Add(new("EMSR-008", "A retenção não pode ser negativa."));
        DomainException.ThrowIfAny(v);
        var vessel = await db
            .Vessel.AsNoTracking()
            .Where(v => v.VslId == i.VesselId)
            .Select(v => v.VslName)
            .FirstOrDefaultAsync(ct)
            ?? throw Missing("Embarcação");
        var docs = await db
            .SalesDocument.AsNoTracking()
            .Where(d =>
                d.StatusView!.DocStatus == "N"
                && d.SdcDocType != "RC"
                && d.SdcDocumentDate >= i.PeriodStart
                && d.SdcDocumentDate <= i.PeriodEnd
                && (
                    (d.SdcFisU != null && d.SdcFisU.FisVslId == i.VesselId)
                    || (
                        d.SdcFisUid == null && d.SdcLndU != null && d.SdcLndU.LndVslId == i.VesselId
                    )
                )
            )
            .Select(d => new { d.SdcDocType, d.SdcNetTotal })
            .ToListAsync(ct);
        var revenue = docs.Sum(d => (d.SdcDocType == "NC" ? -1 : 1) * Cents(d.SdcNetTotal));
        var cc = await db
            .CostCenter.Where(c => c.CctVslId == i.VesselId)
            .Select(c => (int?)c.CctId)
            .FirstOrDefaultAsync(ct);
        var costs = Cents(
            await db
                .VwExpenseCost.AsNoTracking()
                .Where(c =>
                    c.ExpCctId == cc
                    && (c.ExpStatus == "APPROVED" || c.ExpStatus == "PAID")
                    && c.ExpExpenseDate >= i.PeriodStart
                    && c.ExpExpenseDate <= i.PeriodEnd
                )
                .SumAsync(c => c.CostAoa, ct)
                ?? 0
        );
        var retained = Cents(i.RetainedAmount);
        var max = EmsRules.ProfitDistributable(revenue, costs, retained, null);
        var distributable = EmsRules.ProfitDistributable(
            revenue,
            costs,
            retained,
            i.DistributableAmount is { } d ? Cents(d) : null
        );
        var partners = await db
            .VesselPartners.AsNoTracking()
            .Where(p =>
                p.VspVslId == i.VesselId
                && p.VspStartDate <= i.PeriodEnd
                && (p.VspEndDate == null || p.VspEndDate >= i.PeriodEnd)
            )
            .OrderByDescending(p => p.VspSharePercent)
            .Select(p => new
            {
                p.VspCppId,
                Name = p.VspCpp.CppCpy.CpyName,
                p.VspSharePercent,
                Bka = p.VspCpp.CppDefaultBkaId,
                Iban = p.VspCpp.CppDefaultBka != null ? p.VspCpp.CppDefaultBka.BkaIban : null,
            })
            .ToListAsync(ct);
        var amounts = EmsRules.ProfitSplit(
            distributable,
            partners.Select(p => p.VspSharePercent).ToList()
        );
        var warnings = new List<string>();
        if (
            await db.Expense.AnyAsync(
                e =>
                    e.ExpCctId == cc
                    && (e.StatusView!.Status == "DRAFT" || e.StatusView.Status == "SUBMITTED")
                    && e.ExpExpenseDate >= i.PeriodStart
                    && e.ExpExpenseDate <= i.PeriodEnd,
                ct
            )
        )
            warnings.Add(
                "Há despesas da embarcação no período ainda por aprovar — não entram no apuramento."
            );
        if (
            await db.Landing.AnyAsync(
                l =>
                    l.LndVslId == i.VesselId
                    && l.StatusView!.Status != "RECONCILED"
                    && !l.LndIsDeleted
                    && DateOnly.FromDateTime(l.LndLandedAt) <= i.PeriodEnd,
                ct
            )
        )
            warnings.Add(
                "Há lotes da embarcação por reconciliar (FSS-RF-014): as vendas diretas podem não estar associadas à pesca."
            );
        if (revenue - costs < 0)
            warnings.Add("Resultado negativo: não há montante a distribuir.");
        return new(
            i.VesselId,
            vessel,
            i.PeriodStart,
            i.PeriodEnd,
            Kz(revenue),
            Kz(costs),
            Kz(revenue - costs),
            Kz(retained),
            Kz(distributable),
            Kz(max),
            partners
                .Select(
                    (p, k) =>
                        new SharePreview(
                            p.VspCppId,
                            p.Name,
                            p.VspSharePercent,
                            Kz(amounts[k]),
                            p.Bka,
                            p.Iban
                        )
                )
                .ToList(),
            warnings
        );
    }

    /// <summary>Cria (ou recalcula, se ainda em rascunho) o apuramento do período com o retrato das quotas.</summary>
    public async Task<int> SaveDistributionAsync(
        DistributionInput i,
        CancellationToken ct = default
    )
    {
        if (
            await db.ProfitDistribution.AnyAsync(
                x =>
                    x.PdsVslId == i.VesselId
                    && x.PdsPeriodStart == i.PeriodStart
                    && x.PdsPeriodEnd == i.PeriodEnd
                    && (x.PdsStatus == "APPROVED" || x.PdsStatus == "PAID"),
                ct
            )
        )
            throw Fail("EMSR-008", "Já existe uma distribuição aprovada para este período.");
        var p = await PreviewAsync(i, ct);
        var d = await db
            .ProfitDistribution.Include(x => x.ProfitDistributionShare)
            .FirstOrDefaultAsync(
                x =>
                    x.PdsVslId == i.VesselId
                    && x.PdsPeriodStart == i.PeriodStart
                    && x.PdsPeriodEnd == i.PeriodEnd,
                ct
            );
        if (d is null)
        {
            d = new ProfitDistribution
            {
                PdsVslId = i.VesselId,
                PdsPeriodStart = i.PeriodStart,
                PdsPeriodEnd = i.PeriodEnd,
            };
            db.ProfitDistribution.Add(d);
        }
        else
            db.ProfitDistributionShare.RemoveRange(d.ProfitDistributionShare);
        d.PdsStatus = "DRAFT";
        d.PdsRevenueAoa = p.Revenue;
        d.PdsExpensesAoa = p.Expenses;
        d.PdsResultAoa = p.Result;
        d.PdsRetainedAoa = p.Retained;
        d.PdsDistributableAoa = p.Distributable;
        d.PdsRemarks = NullIfBlank(i.Remarks);
        d.PdsApprovedBy = null;
        d.PdsApprovedAt = null;
        foreach (var s in p.Shares)
            d.ProfitDistributionShare.Add(
                new ProfitDistributionShare
                {
                    PdhCppId = s.PartnerId,
                    PdhSharePercent = s.SharePercent,
                    PdhAmountAoa = s.Amount,
                    PdhBkaId = s.BankAccountId,
                }
            );
        await SaveAsync(ct);
        return d.PdsId;
    }

    public async Task ApproveAsync(int id, Guid user, CancellationToken ct = default)
    {
        var d = await db
            .ProfitDistribution.Include(x => x.ProfitDistributionShare)
            .FirstOrDefaultAsync(x => x.PdsId == id, ct)
            ?? throw Missing("Distribuição");
        // estado e segregação de funções (EMSR-008); a soma das parcelas valida-se na gravação (ProfitDistributionRules)
        var v = new List<RuleViolation>();
        if (d.PdsStatus != "DRAFT")
            v.Add(new("EMS-RF-009", "A distribuição já foi aprovada ou anulada."));
        if (d.PdsCreatedBy == user)
            v.Add(
                new(
                    "EMSR-008",
                    "A distribuição é aprovada por quem não a preparou (segregação de funções)."
                )
            );
        DomainException.ThrowIfAny(v);
        d.PdsStatus = "APPROVED";
        d.PdsApprovedBy = user;
        d.PdsApprovedAt = DateTime.UtcNow;
        Outbox.Publish(
            db,
            "EMS",
            "ems.distribution.approved.v1",
            new
            {
                pdsId = d.PdsId,
                vesselId = d.PdsVslId,
                periodStart = d.PdsPeriodStart,
                periodEnd = d.PdsPeriodEnd,
                result = d.PdsResultAoa,
                distributable = d.PdsDistributableAoa,
                shares = d.ProfitDistributionShare.Select(s => new
                {
                    partnerId = s.PdhCppId,
                    percent = s.PdhSharePercent,
                    amount = s.PdhAmountAoa,
                }),
            }
        );
        await Notifications.NotifyRolesAsync(
            db,
            [Roles.Finance, Roles.Partner],
            "PROFIT_DISTRIBUTION",
            "INFO",
            "Distribuição de resultados aprovada",
            $"Período {d.PdsPeriodStart:dd/MM/yyyy}–{d.PdsPeriodEnd:dd/MM/yyyy}: {d.PdsDistributableAoa:N2} Kz pelos sócios.",
            "PROFIT_DISTRIBUTION",
            d.PdsId.ToString(),
            d.PdsVslId,
            ct
        );
        await SaveAsync(ct);
    }

    public async Task PayShareAsync(
        int id,
        int partnerId,
        SharePaymentInput i,
        CancellationToken ct = default
    )
    {
        var d = await db
            .ProfitDistribution.Include(x => x.ProfitDistributionShare)
            .FirstOrDefaultAsync(x => x.PdsId == id, ct)
            ?? throw Missing("Distribuição");
        var s = d.ProfitDistributionShare.FirstOrDefault(x => x.PdhCppId == partnerId);
        var v = new List<RuleViolation>();
        if (d.PdsStatus != "APPROVED")
            v.Add(new("EMSR-004", "Só distribuições aprovadas podem ser pagas."));
        if (d.PdsStatus == "APPROVED" && s is null)
            v.Add(new("EMS-RF-009", "Sócio sem parcela nesta distribuição."));
        if (s?.PdhPaidAt is not null)
            v.Add(new("EMSR-004", "Esta parcela já foi paga."));
        DomainException.ThrowIfAny(v);
        if (s is null)
            throw Missing("Parcela do sócio");
        s.PdhPaidAt = (i.PaidAt ?? DateTime.UtcNow).ToUniversalTime();
        s.PdhBkaId = i.BankAccountId ?? s.PdhBkaId;
        s.PdhReference = NullIfBlank(i.Reference);
        if (d.ProfitDistributionShare.All(x => x.PdhPaidAt is not null || x.PdhAmountAoa == 0))
            d.PdsStatus = "PAID";
        await SaveAsync(ct);
    }

    public async Task CancelAsync(int id, CancellationToken ct = default)
    {
        var d = await db
            .ProfitDistribution.Include(x => x.ProfitDistributionShare)
            .FirstOrDefaultAsync(x => x.PdsId == id, ct)
            ?? throw Missing("Distribuição");
        if (
            d.PdsStatus is "PAID" or "CANCELLED"
            || d.ProfitDistributionShare.Any(x => x.PdhPaidAt is not null)
        )
            throw Fail("EMSR-008", "A distribuição já tem pagamentos ou está fechada.");
        d.PdsStatus = "CANCELLED";
        await SaveAsync(ct);
    }
}
