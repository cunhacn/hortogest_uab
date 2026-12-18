/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;
using HortoGest.Infrastructure.Data;
using HortoGest.Modules.Fss.Rules;
using HortoGest.Modules.Fss.Services;
using HortoGest.Platform.Sync;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fss.Sync;

/// <summary>
/// Protocolo v1 (ADR-054): o numerário esperado e a diferença deixaram de ser gravados na sessão (calculados, FSSR-011);
/// para o POS antigo, a linha da sessão leva-os calculados.
/// </summary>
public sealed class CashSessionRowDecorator : ISyncRowDecorator
{
    public string Table => "CASH_SESSION";

    public async Task DecorateAsync(
        HortoGestDbContext db,
        IReadOnlyList<JsonObject> rows,
        CancellationToken ct
    )
    {
        foreach (var r in rows)
        {
            if (!Guid.TryParse(r["css_uid"]?.ToString(), out var uid))
                continue;
            var s = await db
                .CashSession.AsNoTracking()
                .FirstOrDefaultAsync(x => x.CssUid == uid, ct);
            if (s is null)
                continue;
            var expected = SalesDocumentService.Kz(
                await CashSessionRules.ExpectedCentsAsync(db, uid, s.CssOpeningFloat, ct)
            );
            r["css_expected_cash"] =
                s.CssClosedAt is null && s.CssStatus == "OPEN" ? null : expected;
            r["css_difference"] =
                s.CssCountedCash is { } c && s.CssStatus != "OPEN" ? c - expected : null;
        }
    }
}
