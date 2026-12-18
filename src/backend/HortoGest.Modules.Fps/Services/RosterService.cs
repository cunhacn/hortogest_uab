/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Fps;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Modules.Fps.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Services;

/// <summary>
/// UC-FPS-08 — escala da pesca (ADR-FPS-06): tripulação planeada (fps.FISHING_CREW), barcos de apoio e visitantes.
/// Só antes da partida; as presenças efetivas são da partida (<see cref="DepartureService"/>).
/// </summary>
[UseCase("UC-FPS-08")]
[Owns(typeof(FishingCrew))]
[Owns(typeof(FishingSupportBoats))]
[Owns(typeof(FishingVisitor))]
public sealed class RosterService(HortoGestDbContext db, FishingPlanService plan) : OwnerService(db)
{
    public async Task SetAsync(Guid uid, CrewInput i, CancellationToken ct = default)
    {
        if (await Db.Fishing.FindAsync([uid], ct) is null)
            throw new NotFoundException("Pesca inexistente.");
        if (
            await FishingFacts.StatusAsync(Db, uid, ct)
            is not (FishingRules.Planned or FishingRules.Pending)
        )
            throw new DomainException([
                new("FPS-RF-002.e", "A escala só pode ser alterada antes do início da pesca."),
            ]);
        await using var tx = Db.Database.CurrentTransaction is null
            ? await Db.Database.BeginTransactionAsync(ct)
            : null;
        var existing = await Db.FishingCrew.Where(c => c.FscFisUid == uid).ToListAsync(ct);
        // eliminação lógica: o tablet recebe a remoção na sincronização seguinte (tombstone)
        foreach (
            var gone in existing.Where(e =>
                !e.FscIsDeleted && i.Crew.All(c => c.EmployeeId != e.FscEmpId)
            )
        )
            gone.FscIsDeleted = true;
        var cats = await Db.EmployeeJobCategory.AsNoTracking().ToDictionaryAsync(c => c.EjcId, ct);
        foreach (var c in i.Crew)
        {
            var e = existing.FirstOrDefault(x => x.FscEmpId == c.EmployeeId);
            var points = c.SharePoints
                ?? (cats.TryGetValue(c.JobCategoryId, out var cat) ? cat.EjcDefaultSharePoints : 1);
            if (e is null)
                Db.FishingCrew.Add(
                    new FishingCrew
                    {
                        FscUid = Guid.CreateVersion7(),
                        FscFisUid = uid,
                        FscEmpId = c.EmployeeId,
                        FscEjcId = c.JobCategoryId,
                        FscSharePoints = points,
                    }
                );
            else
            {
                e.FscEjcId = c.JobCategoryId;
                e.FscSharePoints = points;
                e.FscIsDeleted = false;
            }
        }
        if (i.SupportBoats is not null)
        {
            var boats = await Db.FishingSupportBoats.Where(b => b.FsbFisUid == uid).ToListAsync(ct);
            Db.FishingSupportBoats.RemoveRange(
                boats.Where(b => i.SupportBoats.All(s => s.BoatId != b.FsbBtsId))
            );
            foreach (var s in i.SupportBoats)
            {
                var b = boats.FirstOrDefault(x => x.FsbBtsId == s.BoatId)
                    ?? Db.FishingSupportBoats.Add(
                        new FishingSupportBoats
                        {
                            FsbUid = Guid.CreateVersion7(),
                            FsbFisUid = uid,
                            FsbBtsId = s.BoatId,
                        }
                    ).Entity;
                b.FsbSkipperName = s.SkipperName;
                b.FsbCrewCount = s.CrewCount;
                b.FsbPaymentType = s.PaymentType;
                b.FsbAgreedAmount = s.AgreedAmount;
                b.FsbAgreedBoxes = s.AgreedBoxes;
            }
        }
        if (i.Visitors is not null)
        {
            var vis = await Db
                .FishingVisitor.Where(v => v.FsvFisUid == uid && !v.FsvIsDeleted)
                .ToListAsync(ct);
            foreach (var v in vis.Where(v => i.Visitors.All(x => x.Uid != v.FsvUid)))
                v.FsvIsDeleted = true;
            foreach (var x in i.Visitors)
            {
                var v = vis.FirstOrDefault(y => y.FsvUid == x.Uid)
                    ?? Db.FishingVisitor.Add(
                        new FishingVisitor { FsvUid = Guid.CreateVersion7(), FsvFisUid = uid }
                    ).Entity;
                v.FsvFullName = x.FullName;
                v.FsvIdtId = x.IdDocumentTypeId;
                v.FsvIdDocNo = x.IdDocNo;
                v.FsvPurpose = x.Purpose;
                v.FsvPhone = x.Phone;
            }
        }
        await SaveAsync(ct);
        // o mestre escalado passa a ser o mestre do plano (UC-FPS-06)
        if (
            i.Crew.FirstOrDefault(c =>
                cats.TryGetValue(c.JobCategoryId, out var cat) && cat.EjcCanBeMaster
            ) is
            { } master
        )
            await plan.SetMasterAsync(uid, master.EmployeeId, ct);
        if (tx is not null)
            await tx.CommitAsync(ct);
    }
}
