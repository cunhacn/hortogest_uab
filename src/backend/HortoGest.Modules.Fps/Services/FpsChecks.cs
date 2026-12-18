/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Fps;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Services;

/// <summary>
/// Regras de domínio do FPS que consultam a base: elegibilidade de uma pesca, escala de um tripulante, risco meteorológico
/// e estado implícito de um evento. Veem o estado final da gravação em curso (base + alterações pendentes no contexto), por
/// isso servem tanto às regras da gravação como à pré-validação dos ecrãs.
/// </summary>
public static class FpsChecks
{
    /// <summary>
    /// Elegibilidade de uma pesca: FPL-002 estado da embarcação, FPL-006 documentos obrigatórios válidos no dia da partida,
    /// FPL-007 licença com a margem de FPS_LICENSE_EXPIRY_BLOCK_DAYS dias e FPL-010 manutenção preventiva concluída nos
    /// últimos FPS_PREVENTIVE_MAINT_MAX_MONTHS meses.
    /// </summary>
    public static async Task<IReadOnlyList<RuleViolation>> EligibilityAsync(
        HortoGestDbContext db,
        int vesselId,
        DateTime departure,
        CancellationToken ct = default
    )
    {
        var day = DateOnly.FromDateTime(departure);
        var licDays = (int)await db.ParamAsync("FPS_LICENSE_EXPIRY_BLOCK_DAYS", 7, ct);
        var maintMonths = (int)await db.ParamAsync("FPS_PREVENTIVE_MAINT_MAX_MONTHS", 12, ct);
        var status = await FishingFacts.VesselStatusAsync(db, vesselId, ct);
        var certs = await db.ProjectedAsync(
            db.VesselCertificate.Where(c => c.VceVslId == vesselId && c.VceIsActive),
            c => c.VceVslId == vesselId && c.VceIsActive,
            ct
        );
        var types = await db
            .CertificateType.AsNoTracking()
            .Where(t => t.CetIsActive)
            .ToListAsync(ct);
        var v = new List<RuleViolation>();
        if (status?.VssAllowsFishing != true)
            v.Add(new("FPL-002", "A embarcação não está num estado que permita pescas."));
        foreach (var t in types.Where(t => t.CetRequiredForFishing))
            if (
                !certs.Any(c =>
                    c.VceCetId == t.CetId && c.VceValidFrom <= day && day <= c.VceValidTo
                )
            )
                v.Add(new("FPL-006", $"Documento obrigatório inválido ou em falta: {t.CetNamePt}"));
        var licId = types.FirstOrDefault(t => t.CetCode == "FISHING_LICENSE")?.CetId;
        var lic = certs.Where(c => c.VceCetId == licId).ToList();
        if (
            lic.Any(c => c.VceValidFrom <= day && day <= c.VceValidTo)
            && !lic.Any(c => c.VceValidFrom <= day && c.VceValidTo >= day.AddDays(licDays))
        )
            v.Add(
                new("FPL-007", $"A licença de pesca expira a menos de {licDays} dia(s) da partida.")
            );
        var since = departure.AddMonths(-maintMonths);
        var done = (
            await db.ProjectedAsync(
                db.VesselEvents.Where(e =>
                    e.VseVslId == vesselId
                    && e.VseStatus == "DONE"
                    && !e.VseIsDeleted
                    && e.VseEndAt >= since
                ),
                e =>
                    e.VseVslId == vesselId
                    && e.VseStatus == "DONE"
                    && !e.VseIsDeleted
                    && e.VseEndAt >= since,
                ct
            )
        )
            .Select(e => e.VseUid)
            .ToList();
        var preventive =
            done.Count > 0
            && (
                await db.ProjectedAsync(
                    db.VesselMaintenanceEvent.Where(m =>
                        done.Contains(m.VmeVseUid) && m.VmeMaintenanceType == "PREVENTIVE"
                    ),
                    m => done.Contains(m.VmeVseUid) && m.VmeMaintenanceType == "PREVENTIVE",
                    ct
                )
            ).Count > 0;
        if (!preventive)
            v.Add(
                new(
                    "FPL-010",
                    $"Sem manutenção preventiva concluída nos últimos {maintMonths} meses."
                )
            );
        return v;
    }

    /// <summary>
    /// Escalar um tripulante (FPL-003, 004, 012, 021): empregado ativo e de uma categoria de tripulação, sem outra pesca
    /// sobreposta nem repouso inferior a FPS_CREW_MIN_REST_HOURS, sem ausências no período, cédula marítima válida até ao
    /// regresso e uma só vez na escala (<paramref name="listed"/>: os empregados da escala).
    /// </summary>
    public static async Task<IReadOnlyList<RuleViolation>> CrewMemberAsync(
        HortoGestDbContext db,
        Guid trip,
        DateTime dep,
        DateTime ret,
        int emp,
        IReadOnlyCollection<int> listed,
        CancellationToken ct = default
    )
    {
        var e = await db.FindAsync<Employee>([emp], ct);
        if (e is null)
            return [new("FPL-004", $"Empregado {emp} inexistente.")];
        var cat = await db.FindAsync<EmployeeJobCategory>([e.EmpEjcId], ct);
        var rest = (double)await db.ParamAsync("FPS_CREW_MIN_REST_HOURS", 12, ct);
        // outras pescas do tripulante: escalado (antes da partida) ou presente à partida (incluindo última hora)
        var others = (
            await db.ProjectedAsync(
                db.FishingCrew.Where(c =>
                    c.FscEmpId == emp && c.FscFisUid != trip && !c.FscIsDeleted
                ),
                c => c.FscEmpId == emp && c.FscFisUid != trip && !c.FscIsDeleted,
                ct
            )
        )
            .Select(c => c.FscFisUid)
            .ToHashSet();
        foreach (
            var a in await db.ProjectedAsync(
                db.DepartureAttendance.Where(a => a.DatEmpId == emp && !a.DatIsDeleted),
                a => a.DatEmpId == emp && !a.DatIsDeleted,
                ct
            )
        )
            if (
                await db.FindAsync<FishingDeparture>([a.DatFdpUid], ct) is { } d
                && d.FdpFisUid != trip
            )
            {
                if (a.DatPresent)
                    others.Add(d.FdpFisUid);
                else
                    others.Remove(d.FdpFisUid);
            }
        var conflicts = new List<Fishing>();
        foreach (
            var f in others.Count == 0
                ? []
                : await db.ProjectedAsync(
                    db.Fishing.Where(f => others.Contains(f.FisUid)),
                    f => others.Contains(f.FisUid),
                    ct
                )
        )
        {
            if (f.FisIsDeleted)
                continue;
            var st = await FishingFacts.OfAsync(db, f.FisUid, ct);
            if (st.Status == FishingRules.Cancelled)
                continue;
            var (from, to) = FishingFacts.Window(f, st);
            if (from.AddHours(-rest) < ret && dep < to.AddHours(rest))
                conflicts.Add(f);
        }
        var (d0, d1) = (DateOnly.FromDateTime(dep), DateOnly.FromDateTime(ret));
        var absent =
            (
                await db.ProjectedAsync(
                    db.EmployeeAbsence.Where(a =>
                        a.EabEmpId == emp
                        && !a.EabIsDeleted
                        && a.EabStartDate <= d1
                        && d0 <= a.EabEndDate
                    ),
                    a =>
                        a.EabEmpId == emp
                        && !a.EabIsDeleted
                        && a.EabStartDate <= d1
                        && d0 <= a.EabEndDate,
                    ct
                )
            ).Count > 0;
        var v = new List<RuleViolation>();
        if (e.EmpStatus != "ACTIVE")
            v.Add(
                new("FPL-004", $"{e.EmpFullName}: apenas empregados ativos podem ser escalados.")
            );
        if (cat?.EjcIsCrew != true)
            v.Add(
                new(
                    "FPL-004",
                    $"{e.EmpFullName}: só podem ser escalados empregados de categorias de tripulação."
                )
            );
        if (conflicts.Count > 0)
            v.Add(
                new(
                    "FPL-003",
                    $"{e.EmpFullName}: já escalado noutra pesca ({string.Join(", ", conflicts.Select(c => c.FisCode))}) ou sem {rest} h de repouso."
                )
            );
        if (absent)
            v.Add(
                new("FPL-012", $"{e.EmpFullName}: tem uma ausência registada no período da pesca.")
            );
        if (
            cat?.EjcIsCrew == true
            && (e.EmpSeafarerBookExpiry is null || e.EmpSeafarerBookExpiry < d1)
        )
            v.Add(
                new(
                    "FPL-021",
                    $"{e.EmpFullName}: cédula marítima em falta ou caducada na data da pesca."
                )
            );
        if (listed.Count(x => x == emp) > 1)
            v.Add(new("FPL-003", "O mesmo empregado aparece mais do que uma vez na escala."));
        return v;
    }

    /// <summary>FPL-015: risco meteorológico da janela pelas previsões da zona e pelos limiares FPS_RISK_*; nulo sem previsões.</summary>
    public static async Task<string?> RiskAsync(
        HortoGestDbContext db,
        int? area,
        DateTime from,
        DateTime to,
        CancellationToken ct = default
    )
    {
        if (area is null)
            return null;
        var pts = await db
            .ClimateInfo.AsNoTracking()
            .Where(c =>
                c.CliFiaId == area && c.CliValidAt >= from && c.CliValidAt <= to && !c.CliIsObserved
            )
            .Select(c => new WeatherPoint(
                c.CliValidAt,
                c.CliWindSpeedKn ?? 0,
                c.CliWaveHeightM ?? 0,
                c.CliWindGustKn
            ))
            .ToListAsync(ct);
        if (pts.Count == 0)
            return null;
        var t = new RiskThresholds(
            await db.ParamAsync("FPS_RISK_AMBER_BEAUFORT", 5, ct),
            await db.ParamAsync("FPS_RISK_RED_BEAUFORT", 6, ct),
            await db.ParamAsync("FPS_RISK_AMBER_WAVE_M", 1.8m, ct),
            await db.ParamAsync("FPS_RISK_RED_WAVE_M", 2.5m, ct)
        );
        return FishingRules.WeatherRisk(pts, from, to, t);
    }

    /// <summary>FPL-019: estado em que um evento iniciado de um tipo com estado implícito (avaria, manutenção) põe a embarcação.</summary>
    public static async Task<int?> EventVesselStatusAsync(
        HortoGestDbContext db,
        int eventType,
        string status,
        int currentStatus,
        CancellationToken ct = default
    )
    {
        if (status != "IN_PROGRESS")
            return null;
        var t = await db
            .VesselEventsType.AsNoTracking()
            .FirstOrDefaultAsync(x => x.VetId == eventType, ct);
        return t?.VetDefaultVssId is { } vss && vss != currentStatus ? vss : null;
    }
}
