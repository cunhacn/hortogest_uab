/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Fss.Contracts;
using HortoGest.Platform.Security;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fss.Services;

/// <summary>
/// UC-FSS-15 — fecho e reabertura do lote e saídas que não são vendas (fss.LOT_CLOSURE, fss.LOT_CLOSURE_ITEM; ADR-FSS-02):
/// quinhão em peixe, barcos de apoio, perdas, doações e acertos (FSSR-007). O lote só fecha com toda a produção vendida
/// ou abatida (FSSR-014); a reabertura exige motivo (FSSR-015). O estado do lote é derivado (vw_landing_status).
/// </summary>
[UseCase("UC-FSS-15")]
[Owns(typeof(LotClosure))]
[Owns(typeof(LotClosureItem))]
public sealed class LotClosureService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task<Guid> AddItemAsync(
        Guid landing,
        MovementInput i,
        Guid? uid = null,
        CancellationToken ct = default
    )
    {
        if (!await Db.Landing.AnyAsync(x => x.LndUid == landing, ct))
            throw SalesDocumentService.Missing("Desembarque");
        var item = new LotClosureItem
        {
            LciUid = uid ?? Guid.CreateVersion7(),
            LciLndUid = landing,
            LciPrdId = i.ProductId,
            LciItemType = i.Type,
            LciBoxes = i.Boxes,
            LciReason = i.Reason,
            LciEmpId = i.EmployeeId,
            LciFsbUid = i.SupportBoatUid,
            LciOccurredAt = DateTime.UtcNow,
        };
        Db.LotClosureItem.Add(item);
        await SaveAsync(ct);
        return item.LciUid;
    }

    public async Task CloseAsync(Guid landing, Guid? by, CancellationToken ct = default)
    {
        if (!await Db.Landing.AnyAsync(x => x.LndUid == landing, ct))
            throw SalesDocumentService.Missing("Desembarque");
        if (await FssChecks.LotClosedAsync(Db, landing, ct))
            throw new DomainException([new("FSS-RF-014", "Só lotes abertos podem ser fechados.")]);
        // produção toda vendida ou abatida: regra FSSR-014 (LotClosureRules)
        Db.LotClosure.Add(
            new LotClosure
            {
                LclUid = Guid.CreateVersion7(),
                LclLndUid = landing,
                LclClosedAt = DateTime.UtcNow,
                LclClosedBy = by,
            }
        );
        await SaveAsync(ct);
    }

    /// <summary>
    /// FSSR-015: reabre um lote fechado (correção de quantidades, venda tardia, saída esquecida). Exige motivo e fica registado.
    /// Um lote reconciliado não reabre (a reconciliação é um facto do UC-FSS-10 que entrou nos resultados).
    /// </summary>
    public async Task ReopenAsync(
        Guid landing,
        string reason,
        Guid user,
        CancellationToken ct = default
    )
    {
        reason = reason?.Trim() ?? "";
        var l = await Db.Landing.AsNoTracking().FirstOrDefaultAsync(x => x.LndUid == landing, ct)
            ?? throw SalesDocumentService.Missing("Desembarque");
        var v = new List<RuleViolation>();
        if (reason.Length < 5)
            v.Add(new("FSSR-015", "Indique o motivo da reabertura do lote."));
        var open = await Db
            .LotClosure.Where(c =>
                c.LclLndUid == landing && c.LclReopenedAt == null && !c.LclIsDeleted
            )
            .ToListAsync(ct);
        if (open.Count == 0)
            v.Add(new("FSSR-015", "O lote já está aberto."));
        DomainException.ThrowIfAny(v);
        foreach (var c in open)
        {
            c.LclReopenedAt = DateTime.UtcNow;
            c.LclReopenReason = reason;
        }
        var who = await Db
            .AppUser.AsNoTracking()
            .Where(u => u.UsrId == user)
            .Select(u => u.UsrDisplayName)
            .FirstOrDefaultAsync(ct)
            ?? "?";
        Outbox.Publish(
            Db,
            "FSS",
            "fss.landing.reopened.v1",
            new
            {
                lndUid = landing,
                code = l.LndCode,
                fisUid = l.LndFisUid,
                previousStatus = "fechado",
                reason,
                by = user,
            }
        );
        await Notifications.NotifyRolesAsync(
            Db,
            [Roles.Finance, Roles.Management],
            "SYSTEM",
            "WARNING",
            $"Lote {l.LndCode} reaberto",
            $"{who} reabriu o lote {l.LndCode}: {reason}",
            "LANDING",
            landing.ToString(),
            l.LndVslId,
            ct
        );
        await SaveAsync(ct);
    }
}
