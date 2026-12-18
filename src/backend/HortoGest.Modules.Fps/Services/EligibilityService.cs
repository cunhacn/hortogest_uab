/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Fps;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Ownership;

namespace HortoGest.Modules.Fps.Services;

/// <summary>
/// UC-FPS-07 — verificação da elegibilidade (incluído no planeamento e na partida; só lê): embarcação, documentos,
/// manutenção, risco meteorológico e escala, com as mesmas funções que as regras aplicam ao gravar (ADR-FPS-01).
/// </summary>
[UseCase("UC-FPS-07")]
public sealed class EligibilityService(HortoGestDbContext db)
{
    public sealed record EligibilityResult(
        IReadOnlyList<RuleViolation> Violations,
        string? Risk,
        IReadOnlyList<RuleViolation> Warnings
    );

    public sealed record CrewMember(int EmployeeId, int JobCategoryId, decimal? SharePoints);

    /// <summary>FPL-002/006/007/010 + risco meteorológico e avisos (FPL-015).</summary>
    public async Task<EligibilityResult> EligibilityAsync(
        int vesselId,
        DateTime departure,
        DateTime? ret,
        int? areaId,
        CancellationToken ct = default
    )
    {
        var v = await FpsChecks.EligibilityAsync(db, vesselId, Utc(departure), ct);
        var risk = areaId is { } a
            ? await RiskAsync(a, departure, ret ?? departure.AddHours(12), ct)
            : null;
        return new EligibilityResult(v, risk, FishingRules.RiskWarnings(risk));
    }

    /// <summary>Risco meteorológico da janela (previsões guardadas da zona e limiares FPS_RISK_*): a vista VW_FISHING_RISK.</summary>
    public Task<string?> RiskAsync(
        int areaId,
        DateTime from,
        DateTime to,
        CancellationToken ct = default
    ) => FpsChecks.RiskAsync(db, areaId, Utc(from), Utc(to), ct);

    /// <summary>Risco da pesca na sua janela efetiva.</summary>
    public async Task<string?> RiskOfAsync(Fishing f, CancellationToken ct = default)
    {
        var s = await FishingFacts.OfAsync(db, f.FisUid, ct);
        var (from, to) = FishingFacts.Window(f, s);
        return await FpsChecks.RiskAsync(db, f.FisPlannedFiaId, from, to, ct);
    }

    /// <summary>Pré-validação da escala (sem gravar): FPL-003, 004, 012, 021.</summary>
    public async Task<IReadOnlyList<RuleViolation>> ValidateCrewAsync(
        Guid fishingUid,
        DateTime dep,
        DateTime ret,
        IReadOnlyList<CrewMember> crew,
        CancellationToken ct = default
    )
    {
        var listed = crew.Select(c => c.EmployeeId).ToList();
        var result = new List<RuleViolation>();
        foreach (var c in crew)
        foreach (
            var v in await FpsChecks.CrewMemberAsync(
                db,
                fishingUid,
                Utc(dep),
                Utc(ret),
                c.EmployeeId,
                listed,
                ct
            )
        )
            if (!result.Contains(v))
                result.Add(v);
        return result;
    }

    internal static DateTime Utc(DateTime d) =>
        d.Kind == DateTimeKind.Utc ? d : DateTime.SpecifyKind(d, DateTimeKind.Utc);
}
