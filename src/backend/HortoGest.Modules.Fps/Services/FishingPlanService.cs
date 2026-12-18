/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Fps.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Services;

/// <summary>
/// UC-FPS-06 — planear a pesca (fps.FISHING, ADR-FPS-06): datas, embarcação, zona, espécie-alvo, mestre e a autorização
/// do gestor para partir com risco vermelho. A execução (partida, diário, fim, cancelamento) é de outros serviços.
/// </summary>
[UseCase("UC-FPS-06")]
[Owns(typeof(Fishing))]
public sealed class FishingPlanService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task<(Fishing Fishing, IReadOnlyList<RuleViolation> Warnings)> CreateAsync(
        FishingInput i,
        CancellationToken ct = default
    )
    {
        // datas, elegibilidade (FPL-002/006/007/010), risco e avisos (FPL-015): regras da gravação (FishingPlanRules)
        var dep = i.PlannedDepartureAt.ToUniversalTime();
        var f = new Fishing
        {
            FisUid = Guid.CreateVersion7(),
            FisCode = await NextCodeAsync(dep, ct),
            FisVslId = i.VesselId,
            FisPlannedDepartureAt = dep,
            FisPlannedReturnAt = i.PlannedReturnAt.ToUniversalTime(),
            FisDeparturePorId = i.DeparturePortId,
            FisPlannedFiaId = i.AreaId,
            FisTargetFshId = i.TargetFishId,
            FisMasterEmpId = i.MasterEmployeeId,
            FisRemarks = i.Remarks,
        };
        Db.Fishing.Add(f);
        Db.Changes.Warnings.Clear();
        await SaveAsync(ct);
        return (f, Db.Changes.Warnings.ToList());
    }

    public async Task<Fishing?> UpdateAsync(
        Guid uid,
        FishingInput i,
        int? expectedVersion,
        CancellationToken ct = default
    )
    {
        var f = await Db.Fishing.FindAsync([uid], ct);
        if (f is null)
            return null;
        if (expectedVersion is { } ver)
            Db.Entry(f).Property(x => x.FisRowVersion).OriginalValue = ver;
        f.FisVslId = i.VesselId;
        f.FisPlannedDepartureAt = i.PlannedDepartureAt.ToUniversalTime();
        f.FisPlannedReturnAt = i.PlannedReturnAt.ToUniversalTime();
        f.FisDeparturePorId = i.DeparturePortId;
        f.FisPlannedFiaId = i.AreaId;
        f.FisTargetFshId = i.TargetFishId;
        f.FisMasterEmpId = i.MasterEmployeeId;
        f.FisRemarks = i.Remarks;
        await SaveAsync(ct);
        return f;
    }

    /// <summary>Mestre indicado pela escala (UC-FPS-08 pede-o ao plano).</summary>
    public async Task SetMasterAsync(Guid uid, int employeeId, CancellationToken ct = default)
    {
        var f = await Db.Fishing.FindAsync([uid], ct)
            ?? throw new NotFoundException("Pesca inexistente.");
        if (f.FisMasterEmpId == employeeId)
            return;
        f.FisMasterEmpId = employeeId;
        await SaveAsync(ct);
    }

    /// <summary>FPL-015: o gestor autoriza, com justificação, a partida com risco vermelho.</summary>
    public async Task AuthorizeRedRiskAsync(
        Guid uid,
        string reason,
        Guid? by,
        CancellationToken ct = default
    )
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException([
                new("FPL-015", "Indique a justificação da autorização com risco vermelho."),
            ]);
        var f = await Db.Fishing.FindAsync([uid], ct)
            ?? throw new NotFoundException("Pesca inexistente.");
        f.FisRedRiskAuthBy = by;
        f.FisRedRiskAuthAt = DateTime.UtcNow;
        f.FisRedRiskAuthReason = reason.Trim();
        await SaveAsync(ct);
    }

    public async Task<string> NextCodeAsync(DateTime departure, CancellationToken ct = default)
    {
        var prefix = $"P-{departure:yyyy}-";
        var last = await Db
            .Fishing.Where(f => f.FisCode.StartsWith(prefix))
            .Select(f => f.FisCode)
            .OrderByDescending(c => c)
            .FirstOrDefaultAsync(ct);
        var n = last is not null && int.TryParse(last[prefix.Length..], out var x) ? x + 1 : 1;
        return $"{prefix}{n:0000}";
    }
}
