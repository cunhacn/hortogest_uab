/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Infrastructure.Ownership;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Platform.Devices;

/// <summary>
/// UC-PLT-03a — registo e configuração dos dispositivos (plt.DEVICE): o tablet ou o POS regista-se; o administrador dá-lhe
/// nome e embarcação. A aprovação é de outro serviço (<see cref="DeviceApprovalService"/>, ADR-PLT-04).
/// </summary>
[UseCase("UC-PLT-03a")]
[Owns(typeof(Device))]
public sealed class DeviceRegistrationService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task<Device> RegisterAsync(
        Guid id,
        string name,
        string type,
        string? model,
        string? serial,
        string? publicKeyPem,
        CancellationToken ct = default
    )
    {
        var d = await Db.Device.FirstOrDefaultAsync(x => x.DevId == id, ct);
        if (d is not null)
            return d;
        Db.Device.Add(
            d = new Device
            {
                DevId = id,
                DevName = name,
                DevDeviceType = type,
                DevModel = model,
                DevSerialNo = serial,
                DevPublicKeyPem = publicKeyPem,
            }
        );
        await SaveAsync(ct);
        return d;
    }

    public async Task<bool> UpdateAsync(
        Guid id,
        string name,
        int? vesselId,
        CancellationToken ct = default
    )
    {
        var d = await Db.Device.FindAsync([id], ct);
        if (d is null)
            return false;
        d.DevName = name;
        d.DevAssignedVslId = vesselId;
        await SaveAsync(ct);
        return true;
    }

    /// <summary>Retira o dispositivo de serviço (deixa de estar ativo).</summary>
    public async Task RetireAsync(Guid id, CancellationToken ct = default)
    {
        var d = await Db.Device.FindAsync([id], ct)
            ?? throw new HortoGest.Domain.Shared.NotFoundException("Dispositivo inexistente.");
        d.DevIsActive = false;
        await SaveAsync(ct);
    }
}
