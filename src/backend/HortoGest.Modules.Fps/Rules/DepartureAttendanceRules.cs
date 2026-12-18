/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fps.Rules;

/// <summary>Presenças à partida (FPL-011): um registo por tripulante e motivo quando falta; só antes do fim da pesca.</summary>
public sealed class DepartureAttendanceRules : EntityRule<DepartureAttendance>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<DepartureAttendance> e,
        CancellationToken ct
    )
    {
        if (!e.Writing())
            return;
        var a = e.Entity;
        if (!a.DatPresent && string.IsNullOrWhiteSpace(a.DatAbsenceReason))
            ctx.Fail("FPL-011", "Indique o motivo da falta do tripulante.");
        var same = (
            await ctx.ProjectedAsync(
                ctx.Db.DepartureAttendance.Where(x =>
                    x.DatFdpUid == a.DatFdpUid && x.DatEmpId == a.DatEmpId && !x.DatIsDeleted
                ),
                x => x.DatFdpUid == a.DatFdpUid && x.DatEmpId == a.DatEmpId && !x.DatIsDeleted,
                ct
            )
        ).Count;
        if (same > 1)
            ctx.Fail("FPL-003", "O mesmo tripulante aparece mais do que uma vez à partida.");
        if (
            e.Updating()
            && await ctx.Db.FindAsync<FishingDeparture>([a.DatFdpUid], ct) is { } d
            && (
                await ctx.ProjectedAsync(
                    ctx.Db.FishingCompletion.Where(x =>
                        x.FcmFisUid == d.FdpFisUid && !x.FcmIsDeleted
                    ),
                    x => x.FcmFisUid == d.FdpFisUid && !x.FcmIsDeleted,
                    ct
                )
            ).Count > 0
        )
            ctx.Fail("FPS-STATE", "As presenças de uma pesca concluída não podem ser alteradas.");
    }
}
