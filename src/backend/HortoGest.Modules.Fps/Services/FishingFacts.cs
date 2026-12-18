/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Fps;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Rules;

namespace HortoGest.Modules.Fps.Services;

/// <summary>
/// Leitura dos factos da pesca e da embarcação (ADR-053) incluindo as alterações ainda não gravadas do contexto, para as
/// regras e os serviços decidirem com o mesmo estado que a vista fps.vw_fishing_status mostrará depois da gravação.
/// </summary>
public static class FishingFacts
{
    public sealed record State(
        string Status,
        FishingDeparture? Departure,
        FishingCompletion? Completion,
        FishingCancellation? Cancellation
    );

    public static async Task<State> OfAsync(
        HortoGestDbContext db,
        Guid fis,
        CancellationToken ct = default
    )
    {
        var f = await db.FindAsync<Fishing>([fis], ct);
        var dep = (
            await db.ProjectedAsync(
                db.FishingDeparture.Where(x => x.FdpFisUid == fis && !x.FdpIsDeleted),
                x => x.FdpFisUid == fis && !x.FdpIsDeleted,
                ct
            )
        ).FirstOrDefault();
        var end = (
            await db.ProjectedAsync(
                db.FishingCompletion.Where(x => x.FcmFisUid == fis && !x.FcmIsDeleted),
                x => x.FcmFisUid == fis && !x.FcmIsDeleted,
                ct
            )
        ).FirstOrDefault();
        var can = (
            await db.ProjectedAsync(
                db.FishingCancellation.Where(x => x.FcnFisUid == fis && !x.FcnIsDeleted),
                x => x.FcnFisUid == fis && !x.FcnIsDeleted,
                ct
            )
        ).FirstOrDefault();
        var allows = f is not null && await VesselAllowsFishingAsync(db, f.FisVslId, ct);
        return new State(
            FishingRules.DeriveStatus(dep is not null, end is not null, can is not null, allows),
            dep,
            end,
            can
        );
    }

    public static async Task<string> StatusAsync(
        HortoGestDbContext db,
        Guid fis,
        CancellationToken ct = default
    ) => (await OfAsync(db, fis, ct)).Status;

    /// <summary>Estado atual da embarcação: o da última mudança registada (incluindo as do contexto).</summary>
    public static async Task<VesselStatus?> VesselStatusAsync(
        HortoGestDbContext db,
        int vessel,
        CancellationToken ct = default
    )
    {
        var last = (
            await db.ProjectedAsync(
                db.VesselStatusChange.Where(c => c.VscVslId == vessel && !c.VscIsDeleted),
                c => c.VscVslId == vessel && !c.VscIsDeleted,
                ct
            )
        )
            .OrderByDescending(c => c.VscChangedAt)
            .ThenByDescending(c => c.VscId)
            .FirstOrDefault();
        return last is null ? null : await db.FindAsync<VesselStatus>([last.VscToVssId], ct);
    }

    public static async Task<bool> VesselAllowsFishingAsync(
        HortoGestDbContext db,
        int vessel,
        CancellationToken ct = default
    ) => (await VesselStatusAsync(db, vessel, ct))?.VssAllowsFishing == true;

    /// <summary>Janela efetiva da pesca: partida e regresso efetivos quando existem, senão os planeados.</summary>
    public static (DateTime From, DateTime To) Window(Fishing f, State s) =>
        (
            s.Departure?.FdpActualDepartureAt ?? f.FisPlannedDepartureAt,
            s.Completion?.FcmActualReturnAt ?? f.FisPlannedReturnAt
        );
}
