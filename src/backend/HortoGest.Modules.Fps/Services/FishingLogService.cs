/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Ownership;

namespace HortoGest.Modules.Fps.Services;

/// <summary>
/// UC-FPS-10 — diário de bordo (ADR-FPS-06): lances (fps.FISHING_OPERATION), leituras (fps.FISHING_DETAILS) e posições
/// (fps.VESSEL_POSITION). Escritos sobretudo pelo tablet, pela sincronização genérica em nome deste serviço (ADR-PLT-05).
/// </summary>
[UseCase("UC-FPS-10")]
[Owns(typeof(FishingOperation))]
[Owns(typeof(FishingDetails))]
[Owns(typeof(VesselPosition))]
public sealed class FishingLogService(HortoGestDbContext db) : OwnerService(db)
{
    /// <summary>Leitura de bordo (gasóleo, horas de motor, milhas, observação do estado do mar).</summary>
    public async Task<FishingDetails> AddReadingAsync(
        Guid fis,
        string phase,
        DateTime at,
        decimal? fuel,
        decimal? engineHours,
        decimal? logNm,
        string? remarks,
        CancellationToken ct = default
    )
    {
        var d = new FishingDetails
        {
            FsdUid = Guid.CreateVersion7(),
            FsdFisUid = fis,
            FsdRecordedAt = at,
            FsdPhase = phase,
            FsdFuelLevelL = fuel,
            FsdEngineHours = engineHours,
            FsdLogNm = logNm,
            FsdRemarks = remarks,
        };
        Db.FishingDetails.Add(d);
        await SaveAsync(ct);
        return d;
    }
}
