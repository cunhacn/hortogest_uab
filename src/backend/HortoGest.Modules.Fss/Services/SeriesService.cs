/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Infrastructure.Rules;
using HortoGest.Modules.Fss.Agt;
using Microsoft.EntityFrameworkCore;
using InvoiceSeries = HortoGest.Infrastructure.Data.Entities.Fss.InvoiceSeries;

namespace HortoGest.Modules.Fss.Services;

/// <summary>
/// UC-FSS-11b — séries AGT por tipo, ano, estabelecimento e dispositivo (fss.INVOICE_SERIES, FSS-RF-011), pedidas à AGT
/// (solicitarSerie). O próximo número não é gravado: é o seguinte ao último certificado da série (ADR-R2-01).
/// </summary>
[UseCase("UC-FSS-11b")]
[Owns(typeof(InvoiceSeries))]
public sealed class SeriesService(HortoGestDbContext context, SystemParameters par, IAgtClient agt)
    : OwnerService(context)
{
    private HortoGestDbContext db => Db;

    /// <summary>Próximo número da série: o seguinte ao maior certificado (incluindo os ainda não gravados).</summary>
    public static async Task<int> NextNumberAsync(
        HortoGestDbContext db,
        int seriesId,
        int firstNo,
        CancellationToken ct = default
    )
    {
        var last = (
            await db.ProjectedAsync(
                db.DocumentCertification.Where(c => c.DceSerId == seriesId),
                c => c.DceSerId == seriesId,
                ct
            )
        )
            .Select(c => (int?)c.DceNumber)
            .Max();
        return last is { } n ? n + 1 : firstNo;
    }

    /// <summary>A série chegou ao fim do bloco atribuído ao POS?</summary>
    public async Task<bool> ExhaustedAsync(InvoiceSeries s, CancellationToken ct = default) =>
        s.SerLastNo is { } last && await NextNumberAsync(db, s.SerId, s.SerFirstNo, ct) > last;

    public async Task<bool> CloseAsync(int id, CancellationToken ct = default)
    {
        var s = await db.InvoiceSeries.FirstOrDefaultAsync(x => x.SerId == id, ct);
        if (s is null)
            return false;
        s.SerStatus = "CLOSED";
        await SaveAsync(ct);
        return true;
    }

    /// <summary>PLTR-003 (consumidor de plt.device.blocked.v1): as séries do dispositivo bloqueado deixam de poder ser usadas.</summary>
    public async Task CloseDeviceSeriesAsync(Guid device, CancellationToken ct = default)
    {
        foreach (
            var s in await db
                .InvoiceSeries.Where(x => x.SerDevId == device && x.SerStatus == "ACTIVE")
                .ToListAsync(ct)
        )
            s.SerStatus = "CLOSED";
        await SaveAsync(ct);
    }

    public static string CodeFor(string type, int year, Guid? device, bool contingency) =>
        $"HG{(device is { } d ? "P" + d.ToString("N")[^4..].ToUpperInvariant() : "SEDE")}{(contingency ? "C" : "")}{type}{year}";

    /// <summary>Série ativa para emitir; no POS a série indicada tem de ser do próprio dispositivo.</summary>
    public async Task<InvoiceSeries> ForIssueAsync(
        string type,
        int year,
        Guid? device,
        bool contingency,
        int? seriesId,
        CancellationToken ct
    )
    {
        InvoiceSeries? s;
        if (seriesId is { } id)
        {
            s = await db.InvoiceSeries.AsNoTracking().FirstOrDefaultAsync(x => x.SerId == id, ct)
                ?? throw SalesDocumentService.Missing("Série");
        }
        else
            s = await EnsureAsync(type, year, device, contingency, ct);
        // dispositivo, tipo, regime e estado da série: regra FSSR-004 (locked, sales_document_data)
        return s;
    }

    /// <summary>Garante a série (pedindo-a à AGT se não existir). No simulador fica logo ativa.</summary>
    public async Task<InvoiceSeries> EnsureAsync(
        string type,
        int year,
        Guid? device,
        bool contingency,
        CancellationToken ct
    )
    {
        var s = await db
            .InvoiceSeries.AsNoTracking()
            .Where(x =>
                x.SerDocType == type
                && x.SerSeriesYear == year
                && x.SerDevId == device
                && x.SerIsContingency == contingency
                && x.SerStatus != "CLOSED"
            )
            .OrderByDescending(x => x.SerStatus == "ACTIVE")
            .ThenByDescending(x => x.SerId)
            .FirstOrDefaultAsync(ct);
        if (s is not null && s.SerStatus != "EXHAUSTED" && !await ExhaustedAsync(s, ct))
            return s;
        return await RequestAsync(type, year, device, contingency, ct);
    }

    public async Task<InvoiceSeries> RequestAsync(
        string type,
        int year,
        Guid? device,
        bool contingency,
        CancellationToken ct
    )
    {
        var code = CodeFor(type, year, device, contingency);
        var existing = await db.InvoiceSeries.CountAsync(x => x.SerCode.StartsWith(code), ct);
        if (existing > 0)
            code += $"R{existing}";
        var block = await par.IntAsync("FSS_SERIES_BLOCK_SIZE", 500, ct);
        var req = new JsonObject
        {
            ["seriesCode"] = code,
            ["seriesYear"] = year,
            ["documentType"] = type,
            ["firstDocumentNumber"] = 1,
            ["establishmentNumber"] = await par.TextAsync("FSS_ESTABLISHMENT_NO", "SEDE", ct),
            ["seriesContingencyIndicator"] = contingency ? "C" : "N",
            ["taxRegistrationNumber"] = await par.TextAsync("FSS_TAXPAYER_TAX_ID", "", ct),
        };
        var res = await agt.RequestSeriesAsync(req, ct);
        var s = new InvoiceSeries
        {
            SerCode = code,
            SerDocType = type,
            SerSeriesYear = (short)year,
            SerEstablishmentNo = req["establishmentNumber"]!.GetValue<string>(),
            SerDevId = device,
            SerIsContingency = contingency,
            SerFirstNo = 1,
            SerLastNo = device is null ? null : block,
            SerStatus = res.Accepted ? "ACTIVE" : "REQUESTED",
            SerAgtResponse = res.Raw,
        };
        db.InvoiceSeries.Add(s);
        await SaveAsync(ct);
        db.Entry(s).State = EntityState.Detached;
        return s;
    }

    /// <summary>Séries de um POS: FR, FT, RC e NC normais e FR, FT, RC de contingência (FSS-RN-003).</summary>
    public async Task<List<InvoiceSeries>> ProvisionDeviceAsync(
        Guid device,
        int year,
        CancellationToken ct
    )
    {
        var list = new List<InvoiceSeries>();
        foreach (
            var (t, c) in new[]
            {
                ("FR", false),
                ("FT", false),
                ("RC", false),
                ("FR", true),
                ("FT", true),
                ("RC", true),
            }
        )
            list.Add(await EnsureAsync(t, year, device, c, ct));
        return list;
    }
}
