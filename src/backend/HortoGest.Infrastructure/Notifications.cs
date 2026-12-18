/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Infrastructure;

/// <summary>Criação de notificações in-app (PLT-RF-009) para os utilizadores com determinados papéis.</summary>
public static class Notifications
{
    public static async Task NotifyRolesAsync(
        HortoGestDbContext db,
        IEnumerable<string> roles,
        string type,
        string severity,
        string title,
        string body,
        string? entity = null,
        string? key = null,
        int? vesselId = null,
        CancellationToken ct = default
    )
    {
        var r = roles.ToArray();
        var q = db.UserRole.AsNoTracking().Where(u => r.Contains(u.UrsRolCode));
        if (vesselId is { } v)
            q = q.Where(u => u.UrsVslId == null || u.UrsVslId == v);
        var candidates = await q.Select(u => u.UrsUsrId).Distinct().ToListAsync(ct);
        var users = await db
            .AppUser.AsNoTracking()
            .Where(u => candidates.Contains(u.UsrId) && u.UsrIsActive)
            .Select(u => u.UsrId)
            .ToListAsync(ct);
        foreach (var u in users)
            db.Notification.Add(
                new Notification
                {
                    NtfUid = Guid.CreateVersion7(),
                    NtfUsrId = u,
                    NtfChannel = "IN_APP",
                    NtfNotificationType = type,
                    NtfSeverity = severity,
                    NtfTitle = title.Length > 120 ? title[..120] : title,
                    NtfBody = body.Length > 1000 ? body[..1000] : body,
                    NtfEntityName = entity,
                    NtfEntityKey = key,
                    NtfSentAt = DateTime.UtcNow,
                    NtfStatus = "SENT",
                }
            );
    }
}
