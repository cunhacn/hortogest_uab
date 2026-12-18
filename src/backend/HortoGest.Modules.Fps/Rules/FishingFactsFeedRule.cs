/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Modules.Fps.Rules;

/// <summary>
/// Protocolo v1 (ADR-054): quando um facto da execução é registado, a pesca (e a linha da escala, nas presenças) volta a
/// ser enviada aos tablets, para que recebam o estado derivado (FishingRowDecorator, FishingCrewRowDecorator).
/// </summary>
public sealed class FishingFactsFeedRule : IEntityRule
{
    public IReadOnlyCollection<Type> Types { get; } =
    [
        typeof(FishingDeparture),
        typeof(FishingCompletion),
        typeof(FishingCancellation),
        typeof(DepartureAttendance),
    ];

    public async ValueTask DeriveAsync(RuleContext ctx, EntityEntry e, CancellationToken ct)
    {
        if (e.State is not (EntityState.Added or EntityState.Modified))
            return;
        var fis = e.Entity switch
        {
            FishingDeparture d => d.FdpFisUid,
            FishingCompletion c => c.FcmFisUid,
            FishingCancellation x => x.FcnFisUid,
            DepartureAttendance a => (
                await ctx.Db.FindAsync<FishingDeparture>([a.DatFdpUid], ct)
            )?.FdpFisUid
                ?? Guid.Empty,
            _ => Guid.Empty,
        };
        if (await ctx.Db.FindAsync<Fishing>([fis], ct) is not { } f)
            return;
        if (e.Entity is DepartureAttendance att)
        {
            var crew = await ctx
                .Db.FishingCrew.AsNoTracking()
                .Where(c => c.FscFisUid == fis && c.FscEmpId == att.DatEmpId)
                .Select(c => c.FscUid)
                .FirstOrDefaultAsync(ct);
            if (crew != Guid.Empty)
                Feed(ctx, "FISHING_CREW", crew.ToString(), f.FisVslId);
            return;
        }
        Feed(ctx, "FISHING", fis.ToString(), f.FisVslId);
    }

    public ValueTask ValidateAsync(RuleContext ctx, EntityEntry e, CancellationToken ct) =>
        ValueTask.CompletedTask;

    private static void Feed(RuleContext ctx, string table, string key, int vessel) =>
        ctx.Db.ChangeLog.Add(
            new ChangeLog
            {
                ChgTableName = table,
                ChgRowKey = key,
                ChgOperation = 'U',
                ChgChangedAt = ctx.Now,
                ChgScopeVslId = vessel,
            }
        );
}
