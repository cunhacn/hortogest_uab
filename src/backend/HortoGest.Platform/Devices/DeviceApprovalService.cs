/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Infrastructure.Ownership;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Platform.Devices;

/// <summary>
/// UC-PLT-03b — aprovação e bloqueio dos dispositivos (plt.DEVICE_APPROVAL, ADR-PLT-04); o estado do dispositivo é
/// derivado (vw_device_status). O bloqueio publica plt.device.blocked.v1: o FSS fecha as séries do POS (PLTR-003).
/// </summary>
[UseCase("UC-PLT-03b")]
[Owns(typeof(DeviceApproval))]
public sealed class DeviceApprovalService(HortoGestDbContext db) : OwnerService(db)
{
    public const string Approved = "APPROVED",
        Blocked = "BLOCKED",
        Retired = "RETIRED";

    public async Task<bool> DecideAsync(
        Guid deviceId,
        string decision,
        Guid? by,
        string? reason = null,
        CancellationToken ct = default
    )
    {
        if (!await Db.Device.AnyAsync(d => d.DevId == deviceId, ct))
            return false;
        Db.DeviceApproval.Add(
            new DeviceApproval
            {
                DapDevId = deviceId,
                DapDecision = decision,
                DapDecidedBy = by,
                DapDecidedAt = DateTime.UtcNow,
                DapReason = reason,
            }
        );
        if (decision == Blocked)
            Outbox.Publish(Db, "PLT", "plt.device.blocked.v1", new { deviceId });
        await SaveAsync(ct);
        return true;
    }

    /// <summary>Estado derivado do dispositivo (PENDING, ACTIVE, BLOCKED, RETIRED).</summary>
    public Task<string?> StatusAsync(Guid deviceId, CancellationToken ct = default) =>
        Db
            .VwDeviceStatus.AsNoTracking()
            .Where(s => s.DevId == deviceId)
            .Select(s => s.Status)
            .FirstOrDefaultAsync(ct);
}
