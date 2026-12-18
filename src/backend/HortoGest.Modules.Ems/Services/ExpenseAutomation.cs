/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Modules.Ems.Contracts;
using HortoGest.Platform.Security;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Ems.Services;

/// <summary>
/// Despesas geradas automaticamente em rascunho (o Financeiro completa e submete): custos de eventos da embarcação
/// (manutenções, reparações — EMSR-010), taxas de licenças (FPS-RF-007), componente em dinheiro dos barcos de apoio
/// e despesas recorrentes (EMS-RF-006). Idempotente: cada origem só gera uma despesa.
/// </summary>
public sealed class ExpenseAutomation(HortoGestDbContext db, ExpenseService expenses)
{
    private async Task<int> CategoryAsync(string code, CancellationToken ct) =>
        await db.ExpenseCategory.Where(c => c.ExcCode == code).Select(c => c.ExcId).FirstAsync(ct);

    private async Task<int> VesselCcAsync(int vessel, CancellationToken ct) =>
        await db
            .CostCenter.Where(c => c.CctVslId == vessel)
            .Select(c => (int?)c.CctId)
            .FirstOrDefaultAsync(ct)
        ?? await db.CostCenter.Where(c => c.CctCode == "ADMIN").Select(c => c.CctId).FirstAsync(ct);

    public async Task<int> SweepAsync(CancellationToken ct = default)
    {
        var created = 0;
        // eventos concluídos com custo (manutenção, reparação, licenciamento, construção)
        var events = await db
            .VesselEvents.AsNoTracking()
            .Where(e =>
                e.VseStatus == "DONE"
                && e.VseCostImpact > 0
                && e.VseCostClass != "NONE"
                && !db.Expense.Any(x => x.ExpVseUid == e.VseUid)
            )
            .Select(e => new
            {
                e.VseUid,
                e.VseVslId,
                e.VseDescription,
                e.VseCostImpact,
                e.VseCurCode,
                e.VseCostClass,
                e.VseEndAt,
                Cat = e.VseVet.VetCategory,
                Supplier = e.VesselMaintenanceEvent!.VmeSupplierCpyId,
            })
            .ToListAsync(ct);
        foreach (var e in events)
        {
            var cat = e.Cat switch
            {
                "LICENSING" => "LICENSE",
                "INSPECTION" => "OTHER",
                _ => "MAINT",
            };
            var csu = e.Supplier is { } cpy
                ? await db
                    .CompanySupplier.Where(s => s.CsuCpyId == cpy)
                    .Select(s => (int?)s.CsuId)
                    .FirstOrDefaultAsync(ct)
                : null;
            created += await TryAsync(
                new ExpenseInput(
                    await CategoryAsync(cat, ct),
                    DateOnly.FromDateTime((e.VseEndAt ?? DateTime.UtcNow).AddHours(1)),
                    $"{e.VseDescription}",
                    e.VseCostImpact,
                    0,
                    await VesselCcAsync(e.VseVslId, ct),
                    e.VseVslId,
                    EventUid: e.VseUid,
                    SupplierId: csu,
                    SupplierDocType: csu is null ? "NONE" : "FT",
                    Currency: e.VseCurCode ?? "AOA",
                    CostClass: e.VseCostClass,
                    Origin: "EVENT",
                    Remarks: "Gerada a partir do evento da embarcação — confirme o valor faturado."
                ),
                ct
            );
        }
        // taxas de licenças e certificados
        var certs = await db
            .VesselCertificate.AsNoTracking()
            .Where(c => c.VceFeeAmount > 0 && !db.Expense.Any(x => x.ExpVceId == c.VceId))
            .Select(c => new
            {
                c.VceId,
                c.VceVslId,
                c.VceNumber,
                c.VceFeeAmount,
                c.VceFeeCurCode,
                c.VceIssueDate,
                c.VceValidFrom,
                Type = c.VceCet.CetNamePt,
            })
            .ToListAsync(ct);
        foreach (var c in certs)
            created += await TryAsync(
                new ExpenseInput(
                    await CategoryAsync("LICENSE", ct),
                    c.VceIssueDate ?? c.VceValidFrom,
                    $"{c.Type} {c.VceNumber}",
                    c.VceFeeAmount!.Value,
                    0,
                    await VesselCcAsync(c.VceVslId, ct),
                    c.VceVslId,
                    CertificateId: c.VceId,
                    SupplierDocType: "NONE",
                    Currency: c.VceFeeCurCode ?? "AOA",
                    Origin: "LICENSE"
                ),
                ct
            );
        // barcos de apoio pagos (total ou parcialmente) em dinheiro, nas pescas concluídas
        var boats = await db
            .FishingSupportBoats.AsNoTracking()
            .Where(b =>
                !b.FsbIsDeleted
                && b.FsbPaymentType != "FISH"
                && b.FsbAgreedAmount > 0
                && b.FsbFisU.StatusView!.Status == "COMPLETED"
                && !db.Expense.Any(x => x.ExpFsbUid == b.FsbUid)
            )
            .Select(b => new
            {
                b.FsbUid,
                b.FsbFisUid,
                b.FsbAgreedAmount,
                b.FsbCurCode,
                Boat = b.FsbBts.BtsName,
                b.FsbFisU.FisCode,
                b.FsbFisU.FisVslId,
                FisActualReturnAt = (DateTime?)b.FsbFisU.FishingCompletion!.FcmActualReturnAt,
            })
            .ToListAsync(ct);
        foreach (var b in boats)
            created += await TryAsync(
                new ExpenseInput(
                    await CategoryAsync("SUPPORT_BOAT", ct),
                    DateOnly.FromDateTime((b.FisActualReturnAt ?? DateTime.UtcNow).AddHours(1)),
                    $"Barco de apoio {b.Boat} — pesca {b.FisCode}",
                    b.FsbAgreedAmount,
                    0,
                    await VesselCcAsync(b.FisVslId, ct),
                    b.FisVslId,
                    b.FsbFisUid,
                    SupplierDocType: "NONE",
                    Currency: b.FsbCurCode,
                    Origin: "SUPPORT_BOAT"
                ),
                ct,
                fsb: b.FsbUid
            );
        if (created > 0)
            await Notifications.NotifyRolesAsync(
                db,
                [Roles.Finance],
                "EXPENSE_SUGGESTED",
                "INFO",
                $"{created} despesa(s) sugerida(s)",
                "Foram criadas despesas em rascunho a partir de eventos, licenças ou barcos de apoio. Confirme os valores e submeta-as.",
                ct: ct
            );
        await db.SaveChangesAsync(ct);
        return created;
    }

    private async Task<int> TryAsync(ExpenseInput i, CancellationToken ct, Guid? fsb = null)
    {
        try
        {
            await expenses.CreateDraftAsync(i, i.Origin ?? "MANUAL", supportBoat: fsb, ct: ct);
            return 1;
        }
        catch (Domain.Shared.DomainException)
        {
            return 0;
        } // ex.: sem câmbio — fica para a próxima execução
    }

    /// <summary>Aviso diário: despesas aprovadas a vencer nos próximos dias ou vencidas e ainda por pagar.</summary>
    public async Task<int> DueRemindersAsync(
        DateOnly today,
        int days,
        CancellationToken ct = default
    )
    {
        var list = await db
            .Expense.AsNoTracking()
            .Where(e =>
                e.StatusView!.Status == "APPROVED"
                && e.ExpDueDate != null
                && e.ExpDueDate <= today.AddDays(days)
            )
            .Select(e => new
            {
                e.ExpCode,
                e.ExpDueDate,
                e.ExpGrossAmount,
                e.ExpCurCode,
            })
            .ToListAsync(ct);
        if (list.Count == 0)
            return 0;
        var overdue = list.Count(e => e.ExpDueDate < today);
        await Notifications.NotifyRolesAsync(
            db,
            [Roles.Finance],
            "EXPENSE_DUE",
            overdue > 0 ? "WARNING" : "INFO",
            $"{list.Count} despesa(s) a pagar",
            $"{overdue} vencida(s); {string.Join(", ", list.Take(8).Select(e => $"{e.ExpCode} ({e.ExpDueDate:dd/MM})"))}.",
            ct: ct
        );
        await db.SaveChangesAsync(ct);
        return list.Count;
    }
}
