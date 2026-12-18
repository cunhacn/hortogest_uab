/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Fps;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Rules;
using HortoGest.Modules.Fps.Services;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fps.Rules;

/// <summary>
/// Partida (UC-FPS-09): uma por pesca, só de uma pesca planeada (FPS-STATE), embarcação elegível no dia (FPL-002/006/007/010),
/// mestre presente, tripulação mínima e lotação (FPL-013, FPL-011) e autorização do gestor com risco vermelho (FPL-015).
/// </summary>
public sealed class FishingDepartureRules : EntityRule<FishingDeparture>
{
    protected override async ValueTask ValidateAsync(
        RuleContext ctx,
        EntityEntry<FishingDeparture> e,
        CancellationToken ct
    )
    {
        if (e.Deleting())
        {
            ctx.Fail("PLTR-004", "A partida da pesca não pode ser eliminada.");
            return;
        }
        if (!e.Inserting())
        {
            if (
                e.Changed(
                    nameof(FishingDeparture.FdpFisUid),
                    nameof(FishingDeparture.FdpActualDepartureAt)
                )
            )
                ctx.Fail("PLTR-004", "A partida registada não pode ser alterada.");
            return;
        }
        var d = e.Entity;
        var f = await ctx.Db.FindAsync<Fishing>([d.FdpFisUid], ct);
        if (f is null)
        {
            ctx.Fail("FPS-STATE", "Pesca inexistente.");
            return;
        }
        var cancelled =
            (
                await ctx.ProjectedAsync(
                    ctx.Db.FishingCancellation.Where(x =>
                        x.FcnFisUid == f.FisUid && !x.FcnIsDeleted
                    ),
                    x => x.FcnFisUid == f.FisUid && !x.FcnIsDeleted,
                    ct
                )
            ).Count > 0;
        var departures = (
            await ctx.ProjectedAsync(
                ctx.Db.FishingDeparture.Where(x => x.FdpFisUid == f.FisUid && !x.FdpIsDeleted),
                x => x.FdpFisUid == f.FisUid && !x.FdpIsDeleted,
                ct
            )
        ).Count;
        if (cancelled)
            ctx.Fail("FPS-STATE", "Uma pesca CANCELLED não pode ser iniciada.");
        if (departures > 1)
            ctx.Fail("FPS-STATE", "A pesca já foi iniciada.");
        // FPL-002/006/007/010: elegibilidade no dia da partida (inclui o estado da embarcação: uma pesca pendente não parte)
        foreach (
            var v in await FpsChecks.EligibilityAsync(
                ctx.Db,
                f.FisVslId,
                d.FdpActualDepartureAt,
                ct
            )
        )
            ctx.Fail(v.RuleId, v.Message);
        // FPL-013, FPL-011: presenças à partida
        var attendance = await ctx.ProjectedAsync(
            ctx.Db.DepartureAttendance.Where(a => a.DatFdpUid == d.FdpUid && !a.DatIsDeleted),
            a => a.DatFdpUid == d.FdpUid && !a.DatIsDeleted,
            ct
        );
        var crew = new List<CrewPresence>();
        foreach (var a in attendance)
            crew.Add(
                new(
                    a.DatEmpId,
                    (await ctx.Db.FindAsync<EmployeeJobCategory>([a.DatEjcId], ct))?.EjcCanBeMaster
                        == true,
                    a.DatPresent
                )
            );
        var visitors = (
            await ctx.ProjectedAsync(
                ctx.Db.FishingVisitor.Where(v => v.FsvFisUid == f.FisUid && !v.FsvIsDeleted),
                v => v.FsvFisUid == f.FisUid && !v.FsvIsDeleted,
                ct
            )
        ).Count;
        var capacity = (await ctx.Db.FindAsync<Vessel>([f.FisVslId], ct))?.VslCrewCapacity;
        var minCrew = (int)await ctx.ParamAsync("FPS_MIN_CREW", 8, ct);
        foreach (var v in FishingRules.StartViolations(crew, visitors, capacity, minCrew))
            ctx.Fail(v.RuleId, v.Message);
        // FPL-015: com risco vermelho, partir exige a autorização registada no plano
        var risk = await FpsChecks.RiskAsync(
            ctx.Db,
            f.FisPlannedFiaId,
            d.FdpActualDepartureAt,
            f.FisPlannedReturnAt,
            ct
        );
        // protocolo v1 (ADR-054): o tablet antigo escreve a justificação nas observações da partida
        var justification = f.FisRedRiskAuthReason
            ?? (
                ctx.Changes.LegacyV1 && !string.IsNullOrWhiteSpace(d.FdpRemarks)
                    ? d.FdpRemarks
                    : null
            );
        foreach (var v in FishingRules.RiskViolations(risk, justification))
            ctx.Fail(v.RuleId, v.Message);
    }
}
