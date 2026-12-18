/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Ownership;

namespace HortoGest.Modules.Fps.Services;

/// <summary>UC-FPS-03 — licenças e certificados da embarcação (fps.VESSEL_CERTIFICATE, FPS-RF-007).</summary>
[UseCase("UC-FPS-03")]
[Owns(typeof(VesselCertificate))]
public sealed class CertificateService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task<VesselCertificate> AddAsync(
        VesselCertificate c,
        CancellationToken ct = default
    )
    {
        Db.VesselCertificate.Add(c);
        await SaveAsync(ct);
        if (c.VceFeeAmount > 0) // FPS-RF-007: o custo da licença gera despesa no EMS
        {
            Outbox.Publish(
                Db,
                "FPS",
                "fps.vessel.certificate-recorded.v1",
                new
                {
                    certificateId = c.VceId,
                    vesselId = c.VceVslId,
                    fee = c.VceFeeAmount,
                    currency = c.VceFeeCurCode,
                }
            );
            await SaveAsync(ct);
        }
        return c;
    }
}
