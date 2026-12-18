/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Infrastructure.Rules;
using HortoGest.Modules.Fps.Clients;
using HortoGest.Modules.Fps.Endpoints;
using HortoGest.Modules.Fps.Jobs;
using HortoGest.Modules.Fps.Rules;
using HortoGest.Modules.Fps.Services;
using HortoGest.Modules.Fps.Sync;
using HortoGest.Platform.Http;
using HortoGest.Platform.Security;
using HortoGest.Platform.Sync;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HortoGest.Modules.Fps;

/// <summary>Módulo FPS — Fish Planning System.</summary>
public static class FpsModule
{
    public static IServiceCollection AddFps(this IServiceCollection services, IConfiguration config)
    {
        // serviços donos (um por classe da matriz CRUD/AD, ADR-052) e consultas
        services.AddOwnedServices(typeof(FpsModule).Assembly);
        services.AddScoped<VesselService>();
        services.AddScoped<VesselPartnerService>();
        services.AddScoped<CertificateService>();
        services.AddScoped<VesselEventService>();
        services.AddScoped<EmployeeService>();
        services.AddScoped<AbsenceService>();
        services.AddScoped<FishingPlanService>();
        services.AddScoped<EligibilityService>();
        services.AddScoped<RosterService>();
        services.AddScoped<DepartureService>();
        services.AddScoped<FishingLogService>();
        services.AddScoped<CompletionService>();
        services.AddScoped<CancellationService>();
        services.AddScoped<WeatherForecastService>();
        services.AddScoped<HortoGest.Platform.Admin.PartyService>();
        services.AddScoped<HortoGest.Platform.Admin.ExternalApiConfigService>();
        // regras de negócio aplicadas na gravação (ADR-041)
        foreach (
            var r in new IEntityRule[]
            {
                new VesselRules(),
                new VesselStatusChangeRules(),
                new VesselPartnersRules(),
                new VesselEventsRules(),
                new VesselCertificateRules(),
                new FishingPlanRules(),
                new FishingCrewRules(),
                new FishingDepartureRules(),
                new DepartureAttendanceRules(),
                new FishingCompletionRules(),
                new FishingCancellationRules(),
                new FishingFactsFeedRule(),
                new FishingTanksVolumesRules(),
                new EmployeeRules(),
                new EmployeeAbsenceRules(),
            }
        )
            services.AddSingleton(r);
        services.AddScoped<FpsJobs>();
        services
            .AddHttpClient<OpenMeteoClient>(c => c.Timeout = TimeSpan.FromSeconds(30))
            .AddTypedClient(
                (http, sp) =>
                    new OpenMeteoClient(http) { ApiKey = config["HortoGest:OpenMeteoApiKey"] }
            );
        // sincronização do tablet: um tratamento por classe (ADR-PLT-05) e conversão do protocolo v1 (ADR-054)
        services.AddScoped<ISyncCommandHandler, DepartureSyncHandler>();
        services.AddScoped<ISyncCommandHandler, CompletionSyncHandler>();
        services.AddScoped<ISyncCommandHandler, FishingV1Handler>();
        services.AddScoped<ISyncCommandHandler, FishingCrewV1Handler>();
        services.AddScoped<ISyncRowDecorator, FishingRowDecorator>();
        services.AddScoped<ISyncRowDecorator, FishingCrewRowDecorator>();
        services.AddScoped<ISyncMutationValidator, FpsSyncValidator>();
        services.AddScoped<ISyncReferenceProvider, FpsTabletReference>();
        services.AddSingleton<IConfigureSyncRegistry, FpsSyncPolicies>();
        return services;
    }

    public static void MapFps(this IEndpointRouteBuilder app)
    {
        app.MapVessels();
        app.MapPeople();
        app.MapFishing();
        app.MapEnvironment();
        app.MapApiGroup("/fps", "FPS — Resumo")
            .RequireAuthorization(Policies.FpsRead)
            .MapGet("/summary", Summary);
    }

    /// <summary>Resumo operacional para a página inicial (frota, próximas pescas, alertas de licenças e manutenções).</summary>
    private static async Task<IResult> Summary(
        HortoGestDbContext db,
        EligibilityService eligibility
    )
    {
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var fleet = await db.VwFleetStatus.AsNoTracking().OrderBy(v => v.VslName).ToListAsync();
        var next = await db
            .Fishing.AsNoTracking()
            .Where(f =>
                !f.FisIsDeleted
                && (
                    f.StatusView!.Status == "IN_PROGRESS"
                    || (
                        (f.StatusView!.Status == "PLANNED" || f.StatusView!.Status == "PENDING")
                        && f.FisPlannedDepartureAt >= now.AddHours(-12)
                    )
                )
            )
            .OrderBy(f => f.FisPlannedDepartureAt)
            .Take(8)
            .Select(f => new
            {
                uid = f.FisUid,
                code = f.FisCode,
                vessel = f.FisVsl.VslName,
                status = f.StatusView!.Status,
                plannedDepartureAt = f.FisPlannedDepartureAt,
                plannedReturnAt = f.FisPlannedReturnAt,
                areaId = f.FisPlannedFiaId,
                crewCount = f.FishingCrew.Count(c => !c.FscIsDeleted),
                area = f.FisPlannedFia != null ? f.FisPlannedFia.FiaName : null,
            })
            .ToListAsync();
        var upcoming = new List<object>();
        foreach (var f in next)
            upcoming.Add(
                new
                {
                    f.uid,
                    f.code,
                    f.vessel,
                    f.status,
                    f.plannedDepartureAt,
                    riskLevel = f.areaId is { } a
                        ? await eligibility.RiskAsync(a, f.plannedDepartureAt, f.plannedReturnAt)
                        : null,
                    f.crewCount,
                    f.area,
                }
            );
        var expiring = await db
            .VesselCertificate.AsNoTracking()
            .Where(c =>
                c.VceIsActive
                && c.VceVsl.VslIsActive
                && c.VceValidTo <= today.AddDays(c.VceCet.CetRenewalLeadDays)
            )
            .Where(c =>
                !db.VesselCertificate.Any(n =>
                    n.VceVslId == c.VceVslId
                    && n.VceCetId == c.VceCetId
                    && n.VceIsActive
                    && n.VceValidTo > c.VceValidTo
                )
            )
            .OrderBy(c => c.VceValidTo)
            .Select(c => new
            {
                vessel = c.VceVsl.VslName,
                type = c.VceCet.CetNamePt,
                validTo = c.VceValidTo,
                daysLeft = c.VceValidTo.DayNumber - today.DayNumber,
            })
            .ToListAsync();
        var month = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var monthStats = (
            await db
                .Fishing.AsNoTracking()
                .Where(f => f.FisPlannedDepartureAt >= month && !f.FisIsDeleted)
                .Select(f => f.StatusView!.Status)
                .ToListAsync()
        )
            .GroupBy(s => s)
            .Select(g => new { status = g.Key, count = g.Count() })
            .ToList();
        var catchKg = await db
            .FishingTanksVolumes.AsNoTracking()
            .Where(t =>
                !t.FtvIsDeleted
                && t.FtvFisU.StatusView!.Status == "COMPLETED"
                && t.FtvFisU.StatusView.ActualDepartureAt >= month
            )
            .SumAsync(t => (decimal?)t.FtvEstimatedWeightKg)
            ?? 0;
        var daysAtSea = (
            await db
                .VwFishingStatus.AsNoTracking()
                .Where(f => f.Status == "COMPLETED" && f.ActualDepartureAt >= month)
                .Select(f => new { f.ActualDepartureAt, f.ActualReturnAt })
                .ToListAsync()
        ).Sum(f => (f.ActualReturnAt!.Value - f.ActualDepartureAt!.Value).TotalDays);
        return Results.Ok(
            new
            {
                fleet = fleet.Select(v => new
                {
                    id = v.VslId,
                    name = v.VslName,
                    status = v.VssNamePt,
                    statusCode = v.VssCode,
                    allowsFishing = v.VssAllowsFishing,
                    nextRequiredDocExpiry = v.NextRequiredDocExpiry,
                    lastPreventiveMaintenance = v.LastPreventiveMaintenance,
                    nextMaintenanceDue = v.NextMaintenanceDue,
                }),
                upcoming,
                expiringCertificates = expiring,
                month = new
                {
                    planned = monthStats.Sum(s => s.count),
                    completed = monthStats.Where(s => s.status == "COMPLETED").Sum(s => s.count),
                    cancelled = monthStats.Where(s => s.status == "CANCELLED").Sum(s => s.count),
                    estimatedCatchKg = catchKg,
                    daysAtSea = Math.Round(daysAtSea, 1),
                    cpueKgPerDay = daysAtSea > 0
                        ? Math.Round(catchKg / (decimal)daysAtSea, 0)
                        : (decimal?)null,
                },
            }
        );
    }
}
