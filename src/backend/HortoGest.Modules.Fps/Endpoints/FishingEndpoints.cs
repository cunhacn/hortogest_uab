/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Security.Claims;
using HortoGest.Domain.Fps;
using HortoGest.Infrastructure.Data;
using HortoGest.Modules.Fps.Contracts;
using HortoGest.Modules.Fps.Services;
using HortoGest.Platform.Http;
using HortoGest.Platform.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Endpoints;

/// <summary>Planeamento, execução e relatórios das pescas (FPS-RF-002, 005, 006; FPL-002..015, 020).</summary>
public static class FishingEndpoints
{
    public static void MapFishing(this IEndpointRouteBuilder app)
    {
        var g = app.MapApiGroup("/fps/fishing", "FPS — Pescas")
            .RequireAuthorization(Policies.FpsRead);
        var w = g.MapGroup("").RequireAuthorization(Policies.FpsWrite);

        // UC-FPS-14/15: lista com o estado derivado (vw_fishing_status) e o risco calculado das previsões guardadas
        g.MapGet(
            "/",
            async (
                HortoGestDbContext db,
                EligibilityService eligibility,
                DateTime? from,
                DateTime? to,
                int? vesselId,
                string? status
            ) =>
            {
                var q = db.Fishing.AsNoTracking().Where(f => !f.FisIsDeleted);
                if (from is not null)
                    q = q.Where(f => f.FisPlannedReturnAt >= from.Value.ToUniversalTime());
                if (to is not null)
                    q = q.Where(f => f.FisPlannedDepartureAt < to.Value.ToUniversalTime());
                if (vesselId is not null)
                    q = q.Where(f => f.FisVslId == vesselId);
                if (!string.IsNullOrWhiteSpace(status))
                    q = q.Where(f => f.StatusView!.Status == status);
                var list = await q.OrderBy(f => f.FisPlannedDepartureAt)
                    .Take(500)
                    .Select(f => new
                    {
                        uid = f.FisUid,
                        code = f.FisCode,
                        status = f.StatusView!.Status,
                        vesselId = f.FisVslId,
                        vessel = f.FisVsl.VslName,
                        plannedDepartureAt = f.FisPlannedDepartureAt,
                        plannedReturnAt = f.FisPlannedReturnAt,
                        actualDepartureAt = f.StatusView.ActualDepartureAt,
                        actualReturnAt = f.StatusView.ActualReturnAt,
                        area = f.FisPlannedFia != null ? f.FisPlannedFia.FiaName : null,
                        areaId = f.FisPlannedFiaId,
                        targetFish = f.FisTargetFsh != null ? f.FisTargetFsh.FshNamePt : null,
                        master = f.FisMasterEmp != null ? f.FisMasterEmp.EmpFullName : null,
                        crewCount = f.FishingCrew.Count(c => !c.FscIsDeleted),
                        pendingReason = f.StatusView.PendingReason,
                        cancelReason = f.StatusView.CancelReasonCode,
                        estimatedCatchKg = f
                            .FishingTanksVolumes.Where(t => !t.FtvIsDeleted)
                            .Sum(t => (decimal?)t.FtvEstimatedWeightKg),
                    })
                    .ToListAsync();
                var risks = new Dictionary<Guid, string?>();
                foreach (
                    var f in list.Where(f =>
                        f.areaId is not null && f.status is "PLANNED" or "PENDING" or "IN_PROGRESS"
                    )
                )
                    risks[f.uid] = await eligibility.RiskAsync(
                        f.areaId!.Value,
                        f.actualDepartureAt ?? f.plannedDepartureAt,
                        f.actualReturnAt ?? f.plannedReturnAt
                    );
                return Results.Ok(
                    list.Select(f => new
                    {
                        f.uid,
                        f.code,
                        f.status,
                        f.vesselId,
                        f.vessel,
                        f.plannedDepartureAt,
                        f.plannedReturnAt,
                        f.actualDepartureAt,
                        f.actualReturnAt,
                        f.area,
                        f.targetFish,
                        f.master,
                        riskLevel = risks.GetValueOrDefault(f.uid),
                        f.crewCount,
                        f.pendingReason,
                        f.cancelReason,
                        f.estimatedCatchKg,
                    })
                );
            }
        );

        // UC-FPS-07: elegibilidade e risco ao planear (sem gravar)
        g.MapGet(
            "/eligibility",
            async (
                int vesselId,
                DateTime departure,
                DateTime? @return,
                int? areaId,
                EligibilityService svc
            ) =>
            {
                var r = await svc.EligibilityAsync(
                    vesselId,
                    departure.ToUniversalTime(),
                    @return?.ToUniversalTime(),
                    areaId
                );
                return Results.Ok(
                    new
                    {
                        eligible = r.Violations.Count == 0,
                        checks = new[] { "FPL-002", "FPL-006", "FPL-007", "FPL-010" }.Select(
                            id => new
                            {
                                ruleId = id,
                                ok = r.Violations.All(v => v.RuleId != id),
                                messages = r
                                    .Violations.Where(v => v.RuleId == id)
                                    .Select(v => v.Message),
                            }
                        ),
                        violations = r.Violations.Select(v => new
                        {
                            ruleId = v.RuleId,
                            message = v.Message,
                        }),
                        riskLevel = r.Risk,
                        warnings = r.Warnings.Select(v => new
                        {
                            ruleId = v.RuleId,
                            message = v.Message,
                        }),
                    }
                );
            }
        );

        // UC-FPS-07: verificação da escala em tempo real (FPL-003/004/012/021) sem gravar
        g.MapPost("/crew-check", async (CrewCheckInput i, EligibilityService svc) =>
        {
            var v = await svc.ValidateCrewAsync(
                i.FishingUid ?? Guid.Empty,
                i.PlannedDepartureAt.ToUniversalTime(),
                i.PlannedReturnAt.ToUniversalTime(),
                i.Crew
            );
            return Results.Ok(
                new
                {
                    ok = v.Count == 0,
                    violations = v.Select(x => new { ruleId = x.RuleId, message = x.Message }),
                }
            );
        });

        g.MapGet(
            "/{uid:guid}",
            async (
                Guid uid,
                HortoGestDbContext db,
                EligibilityService eligibility,
                HttpResponse res
            ) =>
                await DetailAsync(db, uid, res, eligibility) is { } d
                    ? Results.Ok(d)
                    : Problems.NotFound("Pesca")
        );

        // UC-FPS-06: planear
        w.MapPost("/", async (FishingInput i, FishingPlanService plan) =>
        {
            var (f, warnings) = await plan.CreateAsync(i);
            return Results.Created(
                $"/api/v1/fps/fishing/{f.FisUid}",
                new
                {
                    uid = f.FisUid,
                    code = f.FisCode,
                    warnings = warnings.Select(v => new { ruleId = v.RuleId, message = v.Message }),
                }
            );
        });

        w.MapPut(
            "/{uid:guid}",
            async (Guid uid, FishingInput i, HttpRequest req, FishingPlanService plan) =>
                await plan.UpdateAsync(uid, i, req.IfMatch()) is { } f
                    ? Results.Ok(new { uid, rowVersion = f.FisRowVersion })
                    : Problems.NotFound("Pesca")
        );

        // FPL-015: autorização do gestor para partir com risco vermelho (fica no plano)
        w.MapPost(
            "/{uid:guid}/red-risk-authorization",
            async (Guid uid, CancelInput i, FishingPlanService plan, ClaimsPrincipal user) =>
            {
                await plan.AuthorizeRedRiskAsync(uid, i.ReasonText ?? i.ReasonCode, user.UserId());
                return Results.NoContent();
            }
        );

        // UC-FPS-08: escala (tripulação, barcos de apoio e visitantes)
        w.MapPut("/{uid:guid}/crew", async (Guid uid, CrewInput i, RosterService roster) =>
        {
            await roster.SetAsync(uid, i);
            return Results.NoContent();
        });

        // UC-FPS-09: iniciar pela web (alternativa à app de bordo; mesmas regras que a sincronização)
        g.MapPost(
                "/{uid:guid}/start",
                async (
                    Guid uid,
                    StartInput i,
                    HortoGestDbContext db,
                    DepartureService departures,
                    FishingPlanService plan,
                    ClaimsPrincipal user
                ) =>
                {
                    var f = await db
                        .Fishing.AsNoTracking()
                        .FirstOrDefaultAsync(x => x.FisUid == uid);
                    if (f is null)
                        return Problems.NotFound("Pesca");
                    if (
                        !user.CanActOnVessel(
                            f.FisVslId,
                            Roles.Master,
                            Roles.FleetManager,
                            Roles.Management
                        )
                    )
                        return Results.Forbid();
                    var status = await FishingFacts.StatusAsync(db, uid);
                    if (status != FishingRules.Planned)
                        return Problems.Rule(
                            "FPS-STATE",
                            $"Uma pesca no estado {status} não pode ser iniciada."
                        );
                    // FPL-015: a justificação do gestor com risco vermelho fica no plano (UC-FPS-06)
                    if (
                        !string.IsNullOrWhiteSpace(i.RiskOverrideReason)
                        && f.FisRedRiskAuthReason is null
                    )
                        await plan.AuthorizeRedRiskAsync(uid, i.RiskOverrideReason, user.UserId());
                    await departures.StartAsync(uid, i);
                    return Results.Ok(new { uid, status = FishingRules.InProgress });
                }
            )
            .RequireAuthorization(Policies.FpsOnboard);

        // UC-FPS-11: finalizar
        g.MapPost(
                "/{uid:guid}/complete",
                async (
                    Guid uid,
                    CompleteInput i,
                    HortoGestDbContext db,
                    CompletionService completions,
                    ClaimsPrincipal user
                ) =>
                {
                    var f = await db
                        .Fishing.AsNoTracking()
                        .FirstOrDefaultAsync(x => x.FisUid == uid);
                    if (f is null)
                        return Problems.NotFound("Pesca");
                    if (
                        !user.CanActOnVessel(
                            f.FisVslId,
                            Roles.Master,
                            Roles.FleetManager,
                            Roles.Management
                        )
                    )
                        return Results.Forbid();
                    if (await FishingFacts.StatusAsync(db, uid) != FishingRules.InProgress)
                        return Problems.Rule(
                            "FPS-STATE",
                            "Só pescas em curso podem ser finalizadas."
                        );
                    await completions.CompleteAsync(uid, i);
                    return Results.Ok(new { uid, status = FishingRules.Completed });
                }
            )
            .RequireAuthorization(Policies.FpsOnboard);

        // UC-FPS-12: cancelar
        w.MapPost(
            "/{uid:guid}/cancel",
            async (
                Guid uid,
                CancelInput i,
                HortoGestDbContext db,
                CancellationService cancellations
            ) =>
            {
                if (await db.Fishing.FindAsync(uid) is null)
                    return Problems.NotFound("Pesca");
                var status = await FishingFacts.StatusAsync(db, uid);
                if (status is not (FishingRules.Planned or FishingRules.Pending))
                    return Problems.Rule(
                        "FPS-STATE",
                        $"Uma pesca no estado {status} não pode ser cancelada."
                    );
                await cancellations.CancelAsync(uid, i.ReasonCode, i.ReasonText);
                return Results.Ok(new { uid, status = FishingRules.Cancelled });
            }
        );
    }

    /// <summary>Detalhe completo / relatório da pesca (FPS-RF-005.b): manifesto, percurso, lances, produção, consumos.</summary>
    internal static async Task<object?> DetailAsync(
        HortoGestDbContext db,
        Guid uid,
        HttpResponse? res = null,
        EligibilityService? eligibility = null
    )
    {
        var f = await db
            .Fishing.AsNoTracking()
            .Where(x => x.FisUid == uid)
            .Select(x => new
            {
                uid = x.FisUid,
                code = x.FisCode,
                status = x.StatusView!.Status,
                vesselId = x.FisVslId,
                vessel = x.FisVsl.VslName,
                vesselCapacity = x.FisVsl.VslCrewCapacity,
                plannedDepartureAt = x.FisPlannedDepartureAt,
                plannedReturnAt = x.FisPlannedReturnAt,
                actualDepartureAt = x.StatusView.ActualDepartureAt,
                actualReturnAt = x.StatusView.ActualReturnAt,
                departurePortId = x.FisDeparturePorId,
                departurePort = x.FisDeparturePor.PorName,
                landingPort = x.FishingCompletion != null
                    ? x.FishingCompletion.FcmLandingPor.PorName
                    : null,
                areaId = x.FisPlannedFiaId,
                area = x.FisPlannedFia != null ? x.FisPlannedFia.FiaName : null,
                targetFishId = x.FisTargetFshId,
                targetFish = x.FisTargetFsh != null ? x.FisTargetFsh.FshNamePt : null,
                masterEmployeeId = x.FisMasterEmpId,
                master = x.FisMasterEmp != null ? x.FisMasterEmp.EmpFullName : null,
                redRiskAuthorization = x.FisRedRiskAuthReason,
                redRiskAuthorizedAt = x.FisRedRiskAuthAt,
                cancelReasonCode = x.StatusView.CancelReasonCode,
                cancelReasonText = x.StatusView.CancelReasonText,
                pendingReason = x.StatusView.PendingReason,
                remarks = x.FisRemarks,
                rowVersion = x.FisRowVersion,
            })
            .FirstOrDefaultAsync();
        if (f is null)
            return null;
        var riskLevel =
            eligibility is null || f.areaId is null
                ? null
                : await eligibility.RiskAsync(
                    f.areaId.Value,
                    f.actualDepartureAt ?? f.plannedDepartureAt,
                    f.actualReturnAt ?? f.plannedReturnAt
                );
        var departure = await db
            .FishingDeparture.AsNoTracking()
            .Where(d => d.FdpFisUid == uid)
            .Select(d => new
            {
                d.FdpUid,
                d.FdpFuelOnBoardL,
                d.FdpEngineHours,
                d.FdpRemarks,
            })
            .FirstOrDefaultAsync();
        var completion = await db
            .FishingCompletion.AsNoTracking()
            .Where(d => d.FcmFisUid == uid)
            .Select(d => new
            {
                d.FcmFuelLeftL,
                d.FcmEngineHours,
                d.FcmMilesNm,
                d.FcmRemarks,
            })
            .FirstOrDefaultAsync();
        var depUid = departure?.FdpUid;
        var attendance = await db
            .DepartureAttendance.AsNoTracking()
            .Where(a => a.DatFdpUid == depUid && !a.DatIsDeleted)
            .Select(a => new
            {
                a.DatEmpId,
                a.DatPresent,
                a.DatAbsenceReason,
                a.DatLastMinute,
                a.DatEjcId,
                name = a.DatEmp.EmpFullName,
                role = a.DatEjc.EjcName,
                canBeMaster = a.DatEjc.EjcCanBeMaster,
                book = a.DatEmp.EmpSeafarerBookExpiry,
            })
            .ToListAsync();
        if (res is not null)
            res.Headers.ETag = $"\"{f.rowVersion}\"";
        var crew = await db
            .FishingCrew.AsNoTracking()
            .Where(c => c.FscFisUid == uid && !c.FscIsDeleted)
            .OrderByDescending(c => c.FscEjc.EjcCanBeMaster)
            .ThenBy(c => c.FscEmp.EmpFullName)
            .Select(c => new
            {
                uid = c.FscUid,
                employeeId = c.FscEmpId,
                name = c.FscEmp.EmpFullName,
                jobCategoryId = c.FscEjcId,
                role = c.FscEjc.EjcName,
                canBeMaster = c.FscEjc.EjcCanBeMaster,
                sharePoints = c.FscSharePoints,
                seafarerBookExpiry = c.FscEmp.EmpSeafarerBookExpiry,
            })
            .ToListAsync();
        // presenças à partida (DEPARTURE_ATTENDANCE): escalados e tripulantes de última hora
        var crewOut = crew.Select(c =>
                attendance.FirstOrDefault(a => a.DatEmpId == c.employeeId) is { } a
                    ? new
                    {
                        c.uid,
                        c.employeeId,
                        c.name,
                        c.jobCategoryId,
                        c.role,
                        c.canBeMaster,
                        present = (bool?)a.DatPresent,
                        boardedAt = a.DatPresent ? f.actualDepartureAt : null,
                        disembarkedAt = a.DatPresent ? f.actualReturnAt : null,
                        c.sharePoints,
                        absenceReason = a.DatAbsenceReason,
                        c.seafarerBookExpiry,
                        lastMinute = false,
                    }
                    : new
                    {
                        c.uid,
                        c.employeeId,
                        c.name,
                        c.jobCategoryId,
                        c.role,
                        c.canBeMaster,
                        present = (bool?)null,
                        boardedAt = (DateTime?)null,
                        disembarkedAt = (DateTime?)null,
                        c.sharePoints,
                        absenceReason = (string?)null,
                        c.seafarerBookExpiry,
                        lastMinute = false,
                    }
            )
            .Concat(
                attendance
                    .Where(a => crew.All(c => c.employeeId != a.DatEmpId))
                    .Select(a => new
                    {
                        uid = Guid.Empty,
                        employeeId = a.DatEmpId,
                        a.name,
                        jobCategoryId = a.DatEjcId,
                        a.role,
                        a.canBeMaster,
                        present = (bool?)a.DatPresent,
                        boardedAt = a.DatPresent ? f.actualDepartureAt : null,
                        disembarkedAt = a.DatPresent ? f.actualReturnAt : null,
                        sharePoints = (decimal?)null,
                        absenceReason = a.DatAbsenceReason,
                        seafarerBookExpiry = a.book,
                        lastMinute = true,
                    })
            )
            .ToList();
        var details = await db
            .FishingDetails.AsNoTracking()
            .Where(d => d.FsdFisUid == uid && !d.FsdIsDeleted)
            .OrderBy(d => d.FsdRecordedAt)
            .Select(d => new
            {
                uid = d.FsdUid,
                recordedAt = d.FsdRecordedAt,
                phase = d.FsdPhase,
                latitude = d.FsdLatitude,
                longitude = d.FsdLongitude,
                fuelLitres = d.FsdFuelLevelL,
                engineHours = d.FsdEngineHours,
                logNm = d.FsdLogNm,
                beaufort = d.FsdObsBeaufort,
                seaState = d.FsdObsSeaState,
                remarks = d.FsdRemarks,
            })
            .ToListAsync();
        var ops = await db
            .FishingOperation.AsNoTracking()
            .Where(o => o.FopFisUid == uid && !o.FopIsDeleted)
            .OrderBy(o => o.FopSeqNo)
            .Select(o => new
            {
                uid = o.FopUid,
                seqNo = o.FopSeqNo,
                gear = o.FopFgt.FgtNamePt,
                startAt = o.FopStartAt,
                endAt = o.FopEndAt,
                latitude = o.FopStartLat,
                longitude = o.FopStartLon,
                fish = o.FopMainFsh != null ? o.FopMainFsh.FshNamePt : null,
                estimatedCatchKg = o.FopEstimatedCatchKg,
                result = o.FopResult,
            })
            .ToListAsync();
        var tanks = await db
            .FishingTanksVolumes.AsNoTracking()
            .Where(t => t.FtvFisUid == uid && !t.FtvIsDeleted)
            .Select(t => new
            {
                uid = t.FtvUid,
                tankId = t.FtvVtdId,
                tank = t.FtvVtd.VtdName,
                fishId = t.FtvFshId,
                fish = t.FtvFsh.FshNamePt,
                fillPercent = t.FtvFillPercent,
                volumeM3 = t.FtvEstimatedVolumeM3,
                weightKg = t.FtvEstimatedWeightKg,
                boxes = t.FtvEstimatedBoxes,
            })
            .ToListAsync();
        var allocations = await db
            .FishingProductionAllocations.AsNoTracking()
            .Where(a => a.FpaFisUid == uid && !a.FpaIsDeleted)
            .Select(a => new
            {
                uid = a.FpaUid,
                type = a.FpaAllocationType,
                fish = a.FpaFsh.FshNamePt,
                boxes = a.FpaBoxes,
                employee = a.FpaEmp != null ? a.FpaEmp.EmpFullName : null,
                boat = a.FpaFsbU != null ? a.FpaFsbU.FsbBts.BtsName : null,
                remarks = a.FpaRemarks,
            })
            .ToListAsync();
        var visitors = await db
            .FishingVisitor.AsNoTracking()
            .Where(v => v.FsvFisUid == uid && !v.FsvIsDeleted)
            .Select(v => new
            {
                uid = v.FsvUid,
                fullName = v.FsvFullName,
                idDocumentTypeId = v.FsvIdtId,
                idDocNo = v.FsvIdDocNo,
                purpose = v.FsvPurpose,
                phone = v.FsvPhone,
            })
            .ToListAsync();
        var boats = await db
            .FishingSupportBoats.AsNoTracking()
            .Where(b => b.FsbFisUid == uid && !b.FsbIsDeleted)
            .Select(b => new
            {
                uid = b.FsbUid,
                boatId = b.FsbBtsId,
                name = b.FsbBts.BtsName,
                skipperName = b.FsbSkipperName,
                crewCount = b.FsbCrewCount,
                paymentType = b.FsbPaymentType,
                agreedAmount = b.FsbAgreedAmount,
                agreedBoxes = b.FsbAgreedBoxes,
            })
            .ToListAsync();
        var positions = await db
            .VesselPosition.AsNoTracking()
            .Where(p => p.VpoFisUid == uid)
            .OrderBy(p => p.VpoRecordedAt)
            .Select(p => new
            {
                at = p.VpoRecordedAt,
                lat = p.VpoLatitude,
                lon = p.VpoLongitude,
                sog = p.VpoSogKn,
            })
            .ToListAsync();
        // histórico de estados derivado dos factos (ADR-053): plano, partida, fim e cancelamento
        var created = await db
            .Fishing.AsNoTracking()
            .Where(x => x.FisUid == uid)
            .Select(x => x.FisCreatedAt)
            .FirstAsync();
        var history = new List<HistoryItem> { new(created, null, "PLANNED", "USER", null, null) };
        if (f.actualDepartureAt is { } da)
            history.Add(new(da, "PLANNED", "IN_PROGRESS", "USER", null, departure?.FdpRemarks));
        if (f.actualReturnAt is { } ra)
            history.Add(new(ra, "IN_PROGRESS", "COMPLETED", "USER", null, completion?.FcmRemarks));
        if (
            await db
                .FishingCancellation.AsNoTracking()
                .Where(x => x.FcnFisUid == uid)
                .FirstOrDefaultAsync() is
            { } cn
        )
            history.Add(
                new(
                    cn.FcnCancelledAt,
                    "PLANNED",
                    "CANCELLED",
                    cn.FcnSource == "SCHEDULER" ? "RULE" : "USER",
                    cn.FcnSource == "SCHEDULER" ? "FPL-005" : null,
                    cn.FcnReasonText
                )
            );
        var events = await db
            .VesselEvents.AsNoTracking()
            .Where(e => e.VseFisUid == uid && !e.VseIsDeleted)
            .Select(e => new
            {
                uid = e.VseUid,
                type = e.VseVet.VetName,
                description = e.VseDescription,
                startAt = e.VseStartAt,
                status = e.VseStatus,
            })
            .ToListAsync();

        var depFuel = departure?.FdpFuelOnBoardL
            ?? details.FirstOrDefault(d => d.phase == "DEPARTURE")?.fuelLitres;
        var arrFuel = completion?.FcmFuelLeftL
            ?? details.LastOrDefault(d => d.phase is "ARRIVAL" or "LANDING")?.fuelLitres;
        var depLog = details.FirstOrDefault(d => d.phase == "DEPARTURE")?.logNm ?? 0;
        var arrLog = completion?.FcmMilesNm is { } miles
            ? miles + depLog
            : details.LastOrDefault(d => d.phase is "ARRIVAL" or "LANDING")?.logNm;
        var hours =
            f.actualDepartureAt is { } a && f.actualReturnAt is { } b
                ? (decimal)(b - a).TotalHours
                : (decimal?)null;
        var catchKg = tanks.Sum(t => t.weightKg);
        var summary = new
        {
            durationHours = hours is null ? null : (decimal?)Math.Round(hours.Value, 1),
            fuelUsedLitres = depFuel is { } f0 && arrFuel is { } f1 ? f0 - f1 : (decimal?)null,
            distanceNm = arrLog is { } nm ? nm - depLog : (decimal?)null,
            estimatedCatchKg = catchKg,
            estimatedBoxes = tanks.Sum(t => t.boxes ?? 0),
            operations = ops.Count,
            peopleOnBoard = crewOut.Count(c => c.present == true) + visitors.Count,
            cpueKgPerDay = hours is > 0
                ? Math.Round(catchKg / (hours.Value / 24m), 0)
                : (decimal?)null,
        };
        return new
        {
            fishing = new
            {
                f.uid,
                f.code,
                f.status,
                f.vesselId,
                f.vessel,
                f.vesselCapacity,
                f.plannedDepartureAt,
                f.plannedReturnAt,
                f.actualDepartureAt,
                f.actualReturnAt,
                f.departurePortId,
                f.departurePort,
                f.landingPort,
                f.areaId,
                f.area,
                f.targetFishId,
                f.targetFish,
                f.masterEmployeeId,
                f.master,
                riskLevel,
                f.redRiskAuthorization,
                f.redRiskAuthorizedAt,
                f.cancelReasonCode,
                f.cancelReasonText,
                f.pendingReason,
                f.remarks,
                f.rowVersion,
            },
            summary,
            crew = crewOut,
            visitors,
            supportBoats = boats,
            details,
            operations = ops,
            tanks,
            allocations,
            positions,
            history,
            events,
        };
    }

    private sealed record HistoryItem(
        DateTime At,
        string? From,
        string To,
        string Source,
        string? RuleId,
        string? Reason
    );
}
