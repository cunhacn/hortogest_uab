/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Ems;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Platform.Security;
using Microsoft.EntityFrameworkCore;
using static HortoGest.Modules.Ems.Services.ExpenseService;
using Expense = HortoGest.Infrastructure.Data.Entities.Ems.Expense;

namespace HortoGest.Modules.Ems.Services;

/// <summary>
/// UC-EMS-02 — aprovação da despesa por níveis (ems.EXPENSE_APPROVAL, EMSR-002/003). A decisão que fecha a ronda (último
/// nível aprovado ou rejeição) é marcada como final; o estado da despesa deriva daí (VW_EXPENSE_STATUS, ADR-EMS-01).
/// </summary>
[UseCase("UC-EMS-02")]
[Owns(typeof(ExpenseApproval))]
public sealed class ApprovalService(HortoGestDbContext db) : OwnerService(db)
{
    /// <summary>Níveis de aprovação exigidos (EMSR-003).</summary>
    public async Task<IReadOnlyList<(int Level, string Role)>> RequiredAsync(
        Expense e,
        CancellationToken ct
    ) =>
        (await EmsChecks.LevelsAsync(Db, e.ExpAmountAoa, e.ExpExcId, ct))
            .Select(l => (l.Level, l.Role))
            .ToList();

    public async Task DecideAsync(
        Guid uid,
        bool approve,
        string? comment,
        Guid user,
        IReadOnlySet<string> roles,
        CancellationToken ct = default
    )
    {
        var e = await Db.Expense.AsNoTracking().FirstOrDefaultAsync(x => x.ExpUid == uid, ct)
            ?? throw Missing("Despesa");
        var st = await EmsChecks.StatusViewAsync(Db, uid, ct);
        var levels = await RequiredAsync(e, ct);
        var done = st?.ApprovalLevelDone ?? 0;
        var next = levels.ElementAtOrDefault(done);
        // estado, segregação de funções (EMSR-002), nível e papel (EMSR-003) e motivo da rejeição
        var v = new List<RuleViolation>();
        if (st?.Status != EmsRules.Submitted)
            v.Add(new("EMS-STATE", "A despesa não está à espera de aprovação."));
        if (e.ExpSubmittedBy == user)
            v.Add(new("EMSR-002", "Quem submete não pode aprovar nem rejeitar a própria despesa."));
        if (st?.Status == EmsRules.Submitted && next == default)
            v.Add(new("EMSR-003", "Não há nível de aprovação pendente."));
        if (next != default && !roles.Contains(next.Role))
            v.Add(
                new(
                    "EMSR-003",
                    $"O nível {next.Level} desta despesa é aprovado pelo papel {next.Role}."
                )
            );
        if (
            await Db.ExpenseApproval.AnyAsync(
                a => a.EapExpUid == uid && a.EapRound == e.ExpSubmissionRound && a.EapUsrId == user,
                ct
            )
        )
            v.Add(
                new(
                    "EMSR-003",
                    "Já decidiu um nível desta despesa: o nível seguinte tem de ser decidido por outra pessoa."
                )
            );
        if (!approve && string.IsNullOrWhiteSpace(comment))
            v.Add(new("EMSR-002", "A rejeição exige motivo."));
        DomainException.ThrowIfAny(v);
        var final = !approve || done + 1 >= levels.Count;
        Db.ExpenseApproval.Add(
            new ExpenseApproval
            {
                EapExpUid = uid,
                EapRound = e.ExpSubmissionRound,
                EapLevel = (short)next.Level,
                EapRole = next.Role,
                EapDecision = approve ? "APPROVED" : "REJECTED",
                EapUsrId = user,
                EapDecidedAt = DateTime.UtcNow,
                EapComment = NullIfBlank(comment),
                EapIsFinal = final,
            }
        );
        if (!approve)
        {
            if (e.ExpSubmittedBy is { } sub)
                Db.Notification.Add(
                    UserNotice(
                        sub,
                        "EXPENSE_REJECTED",
                        "WARNING",
                        $"Despesa {e.ExpCode} rejeitada",
                        comment ?? "",
                        e
                    )
                );
        }
        else if (final)
        {
            Outbox.Publish(
                Db,
                "EMS",
                "ems.expense.approved.v1",
                new
                {
                    expUid = e.ExpUid,
                    code = e.ExpCode,
                    amountAoa = e.ExpAmountAoa,
                    costCenterId = e.ExpCctId,
                    vesselId = e.ExpVslId,
                    fisUid = e.ExpFisUid,
                }
            );
            await Notifications.NotifyRolesAsync(
                Db,
                [Roles.Finance],
                "EXPENSE_TO_PAY",
                "INFO",
                $"Despesa {e.ExpCode} aprovada — por pagar",
                $"{e.ExpDescription} — {e.ExpGrossAmount:N2} {e.ExpCurCode}{(e.ExpDueDate is { } d ? $", vence a {d:dd/MM/yyyy}" : "")}.",
                "EXPENSE",
                e.ExpUid.ToString(),
                ct: ct
            );
        }
        else
        {
            var n = levels[done + 1];
            await Notifications.NotifyRolesAsync(
                Db,
                [n.Role],
                "EXPENSE_APPROVAL",
                "INFO",
                $"Despesa {e.ExpCode} por aprovar (nível {n.Level})",
                $"{e.ExpDescription} — {e.ExpAmountAoa:N2} Kz.",
                "EXPENSE",
                e.ExpUid.ToString(),
                e.ExpVslId,
                ct
            );
        }
        await SaveAsync(ct);
    }

    /// <summary>
    /// Aprovação final registada por quem aprovou o processamento de remunerações (ADR-EMS-02): a despesa gerada não volta
    /// a passar pelos níveis, mas a decisão fica no mesmo rasto.
    /// </summary>
    public async Task ApproveAutomaticAsync(
        Guid uid,
        Guid user,
        string comment,
        CancellationToken ct = default
    )
    {
        var e = await Db.Expense.AsNoTracking().FirstOrDefaultAsync(x => x.ExpUid == uid, ct)
            ?? throw Missing("Despesa");
        var role = (await RequiredAsync(e, ct)).Select(l => l.Role).LastOrDefault()
            ?? Roles.Management;
        Db.ExpenseApproval.Add(
            new ExpenseApproval
            {
                EapExpUid = uid,
                EapRound = e.ExpSubmissionRound,
                EapLevel = 1,
                EapRole = role,
                EapDecision = "APPROVED",
                EapUsrId = user,
                EapDecidedAt = DateTime.UtcNow,
                EapComment = comment,
                EapIsFinal = true,
            }
        );
        await SaveAsync(ct);
    }

    private static Notification UserNotice(
        Guid user,
        string type,
        string sev,
        string title,
        string body,
        Expense e
    ) =>
        new()
        {
            NtfUid = Guid.CreateVersion7(),
            NtfUsrId = user,
            NtfChannel = "IN_APP",
            NtfNotificationType = type,
            NtfSeverity = sev,
            NtfTitle = title,
            NtfBody = body.Length > 1000 ? body[..1000] : body,
            NtfEntityName = "EXPENSE",
            NtfEntityKey = e.ExpUid.ToString(),
            NtfSentAt = DateTime.UtcNow,
            NtfStatus = "SENT",
        };
}
