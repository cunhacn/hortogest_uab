/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Platform.Http;
using HortoGest.Platform.Sync.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Platform.Sync;

public static class SyncEndpoints
{
    public static void MapSync(this IEndpointRouteBuilder app)
    {
        var g = app.MapApiGroup("/sync", "Sincronização");

        g.MapPost(
            "/push",
            async (
                PushRequest req,
                HttpRequest http,
                HortoGestDbContext db,
                SyncService sync,
                CancellationToken ct
            ) =>
            {
                if (await ActiveDeviceAsync(http, db, ct) is not { } d)
                    return DeviceProblem();
                if (req.Mutations.Count > SyncService.MaxBatch)
                    return Problems.Rule(
                        "PLT-RF-007",
                        $"Máximo de {SyncService.MaxBatch} mutações por lote.",
                        413
                    );
                return Results.Ok(new { results = await sync.PushAsync(d, req, ct) });
            }
        );

        g.MapGet(
            "/pull",
            async (
                long? since,
                int? limit,
                HttpRequest http,
                HortoGestDbContext db,
                SyncService sync,
                CancellationToken ct
            ) =>
            {
                if (await ActiveDeviceAsync(http, db, ct) is not { } d)
                    return DeviceProblem();
                return Results.Ok(await sync.PullAsync(d, since ?? 0, limit ?? 500, ct));
            }
        );

        g.MapGet(
            "/reference",
            async (
                HttpRequest http,
                HortoGestDbContext db,
                IEnumerable<ISyncReferenceProvider> providers,
                CancellationToken ct
            ) =>
            {
                if (await ActiveDeviceAsync(http, db, ct) is not { } d)
                    return DeviceProblem();
                var result = new Dictionary<string, object>
                {
                    ["generatedAt"] = DateTime.UtcNow,
                    ["device"] = new
                    {
                        id = d.DevId,
                        name = d.DevName,
                        vesselId = d.DevAssignedVslId,
                    },
                };
                foreach (var p in providers.Where(p => p.DeviceType == d.DevDeviceType))
                foreach (var (k, v) in await p.GetAsync(db, d, ct))
                    result[k] = v;
                return Results.Ok(result);
            }
        );
    }

    /// <summary>PLTR-003: só dispositivos registados, aprovados e com embarcação/âmbito atribuído podem sincronizar.</summary>
    private static async Task<Device?> ActiveDeviceAsync(
        HttpRequest http,
        HortoGestDbContext db,
        CancellationToken ct
    )
    {
        if (!Guid.TryParse(http.Headers["X-Device-Id"].ToString(), out var id))
            return null;
        return await db
            .Device.AsNoTracking()
            .FirstOrDefaultAsync(
                d => d.DevId == id && d.StatusView!.Status == "ACTIVE" && d.DevIsActive,
                ct
            );
    }

    private static IResult DeviceProblem() =>
        Problems.Rule(
            "PLTR-003",
            "Dispositivo não registado, não aprovado ou bloqueado (cabeçalho X-Device-Id).",
            StatusCodes.Status403Forbidden
        );
}
