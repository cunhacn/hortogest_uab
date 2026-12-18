/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;
using HortoGest.Infrastructure.Data;
using HortoGest.Platform.Data;
using HortoGest.Platform.Sync;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Sync;

/// <summary>Protocolo v1 (ADR-054): acrescenta à escala enviada ao tablet as presenças à partida (DEPARTURE_ATTENDANCE).</summary>
public sealed class FishingCrewRowDecorator : ISyncRowDecorator
{
    public string Table => "FISHING_CREW";

    public async Task DecorateAsync(
        HortoGestDbContext db,
        IReadOnlyList<JsonObject> rows,
        CancellationToken ct
    )
    {
        var fis = rows.Select(r =>
                Guid.TryParse(r["fsc_fis_uid"]?.ToString(), out var g) ? g : Guid.Empty
            )
            .Distinct()
            .ToList();
        var att = await db
            .DepartureAttendance.AsNoTracking()
            .Where(a => fis.Contains(a.DatFdpU.FdpFisUid) && !a.DatIsDeleted)
            .Select(a => new
            {
                a.DatFdpU.FdpFisUid,
                a.DatEmpId,
                a.DatPresent,
                a.DatAbsenceReason,
                a.DatFdpU.FdpActualDepartureAt,
                ret = (DateTime?)a.DatFdpU.FdpFisU.FishingCompletion!.FcmActualReturnAt,
            })
            .ToListAsync(ct);
        foreach (var r in rows)
        {
            r["fsc_is_planned"] = true;
            var a = att.FirstOrDefault(x =>
                x.FdpFisUid.ToString() == r["fsc_fis_uid"]?.ToString()
                && x.DatEmpId == r["fsc_emp_id"]?.GetValue<int>()
            );
            r["fsc_present"] = a?.DatPresent;
            r["fsc_absence_reason"] = a?.DatAbsenceReason;
            r["fsc_boarded_at"] = a is { DatPresent: true }
                ? GenericRows.Iso(a.FdpActualDepartureAt)
                : null;
            r["fsc_disembarked_at"] = a is { DatPresent: true, ret: { } ret }
                ? GenericRows.Iso(ret)
                : null;
        }
    }
}
