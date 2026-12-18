/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using HortoGest.Api.Tests.Support;
using HortoGest.Domain.Fss;
using HortoGest.Infrastructure.Data;
using HortoGest.Modules.Fss.Agt;
using HortoGest.Modules.Fss.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HortoGest.Api.Tests;

/// <summary>FSS (R2): vendas, crédito, preços, recebimentos, retificação, lotes, caixa e POS, AGT e SAF-T.</summary>
[Collection("api")]
public sealed class FssTests(ApiFactory api)
{
    private static readonly Guid Mamaze = Guid.Parse("01926000-0000-7000-8000-00000000b001"); // crédito 1 500 000, prazo 7 d
    private static readonly Guid Esperanca = Guid.Parse("01926000-0000-7000-8000-00000000b002"); // crédito 800 000, prazo 7 d (só no teste de contingência)
    private static readonly Guid Rosa = Guid.Parse("01926000-0000-7000-8000-00000000b003"); // crédito 500 000, prazo 15 d, só BI
    private static readonly Guid Joana = Guid.Parse("01926000-0000-7000-8000-00000000b004"); // sem crédito

    private async Task<Guid> OpenLandingAsync()
    {
        await using var s = api.Services.CreateAsyncScope();
        return await s
            .ServiceProvider.GetRequiredService<HortoGestDbContext>()
            .Landing.Where(l => l.StatusView!.Status == "OPEN")
            .Select(l => l.LndUid)
            .FirstAsync();
    }

    private static object Sale(
        string type,
        int product,
        decimal qty,
        Guid? buyer = null,
        Guid? landing = null,
        decimal? price = null,
        object[]? payments = null,
        string? supUser = null,
        string? supPin = null
    ) =>
        new
        {
            uid = Guid.CreateVersion7(),
            docType = type,
            buyerUid = buyer,
            landingUid = landing,
            payments,
            lines = new[]
            {
                new
                {
                    productId = product,
                    quantity = qty,
                    unitPrice = price,
                    supervisorUsername = supUser,
                    supervisorPin = supPin,
                },
            },
        };

    [Fact]
    public async Task Cash_sale_is_numbered_signed_chained_and_moves_stock_FSS_RF_003_FSSR_004_005()
    {
        var c = await api.ClientAsync("vendedora");
        var lot = await OpenLandingAsync();
        var before = await (await c.GetAsync($"/api/v1/fss/landings/{lot}")).Json();
        var remaining = before["balance"]!
            .AsArray()
            .First(b => b!["productId"]!.GetValue<int>() == 1)!["remaining"]!.GetValue<decimal>();

        var r = await (
            await c.PostAsJsonAsync("/api/v1/fss/documents", Sale("FR", 1, 2, landing: lot))
        ).Json(HttpStatusCode.Created);
        var d = r["document"]!;
        Assert.Equal(70000m, d["netTotal"]!.GetValue<decimal>()); // 2 × 35 000
        Assert.Equal(9800m, d["taxPayable"]!.GetValue<decimal>()); // IVA 14 %
        Assert.Equal(79800m, d["grossTotal"]!.GetValue<decimal>());
        Assert.Matches(@"^FR HGSEDEFR\d{4}/\d+$", d["documentNo"]!.GetValue<string>());
        Assert.Equal("999999999", d["customerTaxId"]!.GetValue<string>()); // FSSR-012: consumidor final
        Assert.Equal("NU", d["payments"]![0]!["method"]!.GetValue<string>());
        Assert.Equal(4, r["shortSignature"]!.GetValue<string>().Length);

        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HortoGestDbContext>();
        var doc = await db
            .SalesDocument.AsNoTracking()
            .FirstAsync(x => x.SdcUid == Guid.Parse(d["uid"]!.GetValue<string>()));
        // numeração, cadeia e assinatura na certificação do documento (DOCUMENT_CERTIFICATION, ADR-FSS-01)
        var cert = await db
            .DocumentCertification.AsNoTracking()
            .FirstAsync(x => x.DceSdcUid == doc.SdcUid);
        var prev = await db
            .DocumentCertification.AsNoTracking()
            .FirstAsync(x => x.DceSerId == cert.DceSerId && x.DceNumber == cert.DceNumber - 1);
        Assert.Equal(prev.DceSdcUid, cert.DcePreviousSdcUid);
        var signable = DocumentSigning.Signable(
            cert.DceDocumentNo,
            "5417000001",
            "FR",
            doc.SdcDocumentDate,
            doc.SdcCustomerTaxId,
            "AO",
            doc.SdcCustomerName,
            new DocumentTotals(7_000_000, 980_000, 7_980_000)
        );
        Assert.Equal(DocumentSigning.ChainHash(prev.DceChainHash!, signable), cert.DceChainHash);
        using var pub = RSA.Create();
        pub.ImportFromPem(
            (
                await db.SigningKey.FirstAsync(k => k.SgkPurpose == "TAXPAYER_DOCUMENT")
            ).SgkPublicKeyPem
        );
        Assert.True(DocumentSigning.VerifyJws(cert.DceJwsSignature!, pub));
        Assert.Equal(
            DocumentSigning.CanonicalJson(signable),
            DocumentSigning.PayloadOf(cert.DceJwsSignature!)
        );

        var after = await (await c.GetAsync($"/api/v1/fss/landings/{lot}")).Json();
        Assert.Equal(
            remaining - 2,
            after["balance"]!.AsArray().First(b => b!["productId"]!.GetValue<int>() == 1)![
                "remaining"
            ]!.GetValue<decimal>()
        );

        // idempotência: reenviar o mesmo UID devolve o mesmo documento sem novo número
        var again = await (
            await c.PostAsJsonAsync(
                "/api/v1/fss/documents",
                new
                {
                    uid = doc.SdcUid,
                    docType = "FR",
                    lines = new[] { new { productId = 1, quantity = 2 } },
                }
            )
        ).Json();
        Assert.Equal(cert.DceDocumentNo, again["document"]!["documentNo"]!.GetValue<string>());
        var print = await (
            await c.PostAsync($"/api/v1/fss/documents/{doc.SdcUid}/print", null)
        ).Json();
        Assert.Equal("Original", print["copyLabel"]!.GetValue<string>());
        Assert.Equal(
            "2.ª via",
            (await (await c.PostAsync($"/api/v1/fss/documents/{doc.SdcUid}/print", null)).Json())[
                "copyLabel"
            ]!.GetValue<string>()
        );
    }

    [Fact]
    public async Task Credit_sales_respect_authorization_and_limit_FSSR_001_002_012()
    {
        var c = await api.ClientAsync("vendedora");
        var p = await (
            await c.PostAsJsonAsync("/api/v1/fss/documents", Sale("FT", 2, 1, Joana))
        ).Json(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("FSSR-001", p.RuleIds());
        var over = await (
            await c.PostAsJsonAsync("/api/v1/fss/documents", Sale("FT", 1, 13, Rosa))
        ).Json(HttpStatusCode.UnprocessableEntity); // 13 × 35 000 × 1,14 > 500 000
        Assert.Contains("FSSR-002", over.RuleIds());
        var ok = await (
            await c.PostAsJsonAsync("/api/v1/fss/documents", Sale("FT", 2, 10, Rosa))
        ).Json(HttpStatusCode.Created); // 205 200 Kz
        Assert.Equal("CREDIT", ok["document"]!["paymentTerms"]!.GetValue<string>());
        Assert.Equal(
            DateOnly.FromDateTime(DateTime.UtcNow.AddHours(1)).AddDays(15),
            DateOnly.Parse(ok["document"]!["dueDate"]!.GetValue<string>())
        );

        var buyer = await (await c.GetAsync($"/api/v1/fss/buyers/{Rosa}")).Json();
        Assert.Equal(205200m, buyer["buyer"]!["openAmount"]!.GetValue<decimal>());
        Assert.Equal(500000m - 205200m, buyer["buyer"]!["availableCredit"]!.GetValue<decimal>());

        // só a Direção autoriza crédito, e exige identificação (FSSR-012)
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await c.PostAsJsonAsync(
                    $"/api/v1/fss/buyers/{Joana}/credit",
                    new
                    {
                        authorized = true,
                        limit = 100000,
                        termDays = 7,
                    }
                )
            ).StatusCode
        );
        var dir = await api.ClientAsync("direcao");
        var noId = await (
            await dir.PostAsJsonAsync(
                $"/api/v1/fss/buyers/{Joana}/credit",
                new
                {
                    authorized = true,
                    limit = 100000,
                    termDays = 7,
                }
            )
        ).Json(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("FSSR-012", noId.RuleIds());
    }

    [Fact]
    public async Task Price_below_minimum_needs_supervisor_PIN_FSSR_006()
    {
        var c = await api.ClientAsync("vendedora");
        var lot = await OpenLandingAsync();
        var p = await (
            await c.PostAsJsonAsync(
                "/api/v1/fss/documents",
                Sale("FR", 1, 1, landing: lot, price: 29000)
            )
        ).Json(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("FSSR-006", p.RuleIds());
        await (
            await c.PostAsJsonAsync(
                "/api/v1/fss/documents",
                Sale("FR", 1, 1, landing: lot, price: 29000, supUser: "direcao", supPin: "0000")
            )
        ).Json(HttpStatusCode.UnprocessableEntity);
        var ok = await (
            await c.PostAsJsonAsync(
                "/api/v1/fss/documents",
                Sale(
                    "FR",
                    1,
                    1,
                    landing: lot,
                    price: 29000,
                    supUser: "direcao",
                    supPin: DemoSeeder.DemoSupervisorPin
                )
            )
        ).Json(HttpStatusCode.Created);
        Assert.NotNull(ok["document"]!["lines"]![0]!["priceApprovedBy"]?.GetValue<string>());
        // a Direção a vender no backoffice autoriza o próprio preço
        await (
            await (await api.ClientAsync("direcao")).PostAsJsonAsync(
                "/api/v1/fss/documents",
                Sale("FR", 1, 1, landing: lot, price: 29000)
            )
        ).Json(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Receipts_allocate_FIFO_and_cannot_exceed_debt_FSSR_009()
    {
        var c = await api.ClientAsync("vendedora");
        var st = await (await c.GetAsync($"/api/v1/fss/buyers/{Mamaze}/statement")).Json();
        var open = st["openItems"]!.AsArray().Sum(o => o!["open"]!.GetValue<decimal>());
        var tooMuch = await (
            await c.PostAsJsonAsync(
                "/api/v1/fss/payments",
                new
                {
                    uid = Guid.CreateVersion7(),
                    buyerUid = Mamaze,
                    amount = open + 1,
                    method = "NU",
                }
            )
        ).Json(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("FSSR-009", tooMuch.RuleIds());
        await (
            await c.PostAsJsonAsync(
                "/api/v1/fss/payments",
                new
                {
                    uid = Guid.CreateVersion7(),
                    buyerUid = Mamaze,
                    amount = 1000,
                    method = "CD",
                }
            )
        ).Json(HttpStatusCode.UnprocessableEntity); // referência TPA em falta
        var rc = await (
            await c.PostAsJsonAsync(
                "/api/v1/fss/payments",
                new
                {
                    uid = Guid.CreateVersion7(),
                    buyerUid = Mamaze,
                    amount = 98000,
                    method = "TB",
                    reference = "TRF-1",
                }
            )
        ).Json(HttpStatusCode.Created);
        Assert.StartsWith("RC ", rc["document"]!["documentNo"]!.GetValue<string>());
        var alloc = rc["document"]!["payments"]![0]!["allocations"]!.AsArray();
        Assert.Equal(98000m, alloc.Sum(a => a!["amount"]!.GetValue<decimal>()));
        var after = await (await c.GetAsync($"/api/v1/fss/buyers/{Mamaze}/statement")).Json();
        Assert.Equal(
            open - 98000,
            after["openItems"]!.AsArray().Sum(o => o!["open"]!.GetValue<decimal>())
        );
        Assert.Equal(
            after["movements"]!.AsArray().Last()!["balance"]!.GetValue<decimal>(),
            open - 98000
        );
    }

    [Fact]
    public async Task Credit_note_limited_to_remaining_and_cancellation_rules_FSSR_008_FSS_RF_012()
    {
        var c = await api.ClientAsync("vendedora");
        var fin = await api.ClientAsync("tesouraria");
        var lot = await OpenLandingAsync();
        var ft = (
            await (
                await c.PostAsJsonAsync("/api/v1/fss/documents", Sale("FT", 3, 2, Mamaze, lot))
            ).Json(HttpStatusCode.Created)
        )["document"]!;
        var ftUid = ft["uid"]!.GetValue<string>();
        var line = ft["lines"]![0]!["uid"]!.GetValue<string>();
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await c.PostAsJsonAsync(
                    $"/api/v1/fss/documents/{ftUid}/credit-note",
                    new { uid = Guid.CreateVersion7(), reason = "x" }
                )
            ).StatusCode
        );

        var nc = await (
            await fin.PostAsJsonAsync(
                $"/api/v1/fss/documents/{ftUid}/credit-note",
                new
                {
                    uid = Guid.CreateVersion7(),
                    reason = "Uma caixa devolvida (qualidade)",
                    lines = new[] { new { lineUid = line, quantity = 1 } },
                }
            )
        ).Json(HttpStatusCode.Created);
        Assert.Equal("NC", nc["document"]!["type"]!.GetValue<string>());
        Assert.Equal(ftUid, nc["document"]!["reference"]!["uid"]!.GetValue<string>());
        var over = await (
            await fin.PostAsJsonAsync(
                $"/api/v1/fss/documents/{ftUid}/credit-note",
                new
                {
                    uid = Guid.CreateVersion7(),
                    reason = "erro",
                    lines = new[] { new { lineUid = line, quantity = 2 } },
                }
            )
        ).Json(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("FSSR-008", over.RuleIds());
        var view = await (await c.GetAsync($"/api/v1/fss/documents/{ftUid}")).Json();
        Assert.Equal(
            ft["grossTotal"]!.GetValue<decimal>() / 2,
            view["document"]!["open"]!.GetValue<decimal>()
        );

        // anular: primeiro a NC, depois a fatura; o stock volta ao lote
        var cancelFt = await (
            await fin.PostAsJsonAsync(
                $"/api/v1/fss/documents/{ftUid}/cancel",
                new { reason = "Venda registada em duplicado" }
            )
        ).Json(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("FSS-RF-012", cancelFt.RuleIds());
        await (
            await fin.PostAsJsonAsync(
                $"/api/v1/fss/documents/{nc["document"]!["uid"]}/cancel",
                new { reason = "Retificação errada" }
            )
        ).Json(HttpStatusCode.NoContent);
        await (
            await fin.PostAsJsonAsync(
                $"/api/v1/fss/documents/{ftUid}/cancel",
                new { reason = "Venda registada em duplicado" }
            )
        ).Json(HttpStatusCode.NoContent);
        var cancelled = await (await c.GetAsync($"/api/v1/fss/documents/{ftUid}")).Json();
        Assert.Equal("A", cancelled["document"]!["status"]!.GetValue<string>());
        Assert.Equal("PENDING", cancelled["document"]!["agtStatus"]!.GetValue<string>());

        await using var s = api.Services.CreateAsyncScope();
        var db = s.ServiceProvider.GetRequiredService<HortoGestDbContext>();
        // o documento anulado deixa de contar no balanço do lote (vw_landing_balance só soma documentos em vigor)
        Assert.Equal(
            "A",
            (
                await db
                    .VwSalesDocumentStatus.AsNoTracking()
                    .FirstAsync(x => x.SdcUid == Guid.Parse(ftUid))
            ).DocStatus
        );
        // o documento fiscal é imutável (FSSR-004): a regra de gravação recusa qualquer alteração aos dados fiscais
        var doc = await db.SalesDocument.FirstAsync(d => d.SdcUid == Guid.Parse(ftUid));
        doc.SdcGrossTotal = 1;
        var ex = await Assert.ThrowsAnyAsync<Exception>(() => db.SaveChangesAsync());
        Assert.Contains("FSSR-004", ex.Message);
    }

    [Fact]
    public async Task Landing_balance_and_reconciliation_FSS_RF_008_014_FSSR_007()
    {
        var c = await api.ClientAsync("vendedora");
        Guid fishing;
        await using (var s = api.Services.CreateAsyncScope())
            fishing = await s
                .ServiceProvider.GetRequiredService<HortoGestDbContext>()
                .Fishing.Where(f => f.StatusView!.Status == "COMPLETED" && f.FisVslId == 1)
                .OrderBy(f => f.FishingCompletion!.FcmActualReturnAt)
                .Select(f => f.FisUid)
                .FirstAsync();
        var lot = await (
            await c.PostAsJsonAsync(
                "/api/v1/fss/landings",
                new
                {
                    vesselId = 1,
                    portId = 1,
                    landedAt = DateTime.UtcNow,
                    items = new[]
                    {
                        new { productId = 2, boxes = 10m },
                        new { productId = 4, boxes = 4m },
                    },
                }
            )
        ).Json(HttpStatusCode.Created);
        var uid = lot["uid"]!.GetValue<string>();
        await (
            await c.PostAsJsonAsync(
                "/api/v1/fss/documents",
                Sale("FR", 2, 6, landing: Guid.Parse(uid))
            )
        ).Json(HttpStatusCode.Created);
        var excess = await (
            await c.PostAsJsonAsync(
                $"/api/v1/fss/landings/{uid}/movements",
                new
                {
                    productId = 2,
                    type = "CREW_SHARE",
                    boxes = 5,
                }
            )
        ).Json(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("FSSR-007", excess.RuleIds());
        var noReason = await (
            await c.PostAsJsonAsync(
                $"/api/v1/fss/landings/{uid}/movements",
                new
                {
                    productId = 4,
                    type = "LOSS",
                    boxes = 1,
                }
            )
        ).Json(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("FSSR-007", noReason.RuleIds());
        await (
            await c.PostAsJsonAsync(
                $"/api/v1/fss/landings/{uid}/movements",
                new
                {
                    productId = 2,
                    type = "CREW_SHARE",
                    boxes = 4,
                    employeeId = 1,
                }
            )
        ).Json();

        var fin = await api.ClientAsync("tesouraria");
        var p = await (
            await fin.PostAsJsonAsync(
                $"/api/v1/fss/landings/{uid}/reconcile",
                new { fishingUid = fishing }
            )
        ).Json(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("FSS-RF-014", p.RuleIds()); // 4 caixas de carapeta por vender
        await (
            await c.PostAsJsonAsync(
                $"/api/v1/fss/landings/{uid}/movements",
                new
                {
                    productId = 4,
                    type = "DONATION",
                    boxes = 1,
                }
            )
        ).Json();
        await (
            await c.PostAsJsonAsync(
                $"/api/v1/fss/landings/{uid}/movements",
                new
                {
                    productId = 4,
                    type = "LOSS",
                    boxes = 3,
                    reason = "Deteriorado (sem gelo)",
                }
            )
        ).Json();
        var r = await (
            await fin.PostAsJsonAsync(
                $"/api/v1/fss/landings/{uid}/reconcile",
                new { fishingUid = fishing }
            )
        ).Json();
        Assert.Equal(6 * 18000m, r["revenueNet"]!.GetValue<decimal>());
        var d = await (await c.GetAsync($"/api/v1/fss/landings/{uid}")).Json();
        Assert.Equal("RECONCILED", d["landing"]!["status"]!.GetValue<string>());
        Assert.All(d["sales"]!.AsArray(), x => Assert.NotNull(x));
        await using var sc = api.Services.CreateAsyncScope();
        var db = sc.ServiceProvider.GetRequiredService<HortoGestDbContext>();
        // a reconciliação não altera os documentos (ADR-FSS-01): a pesca fica no facto LOT_RECONCILIATION
        Assert.True(
            await db.LotReconciliation.AnyAsync(x =>
                x.LrcLndUid == Guid.Parse(uid) && x.LrcFisUid == fishing
            )
        );
        Assert.Contains(
            await db
                .OutboxMessage.Where(o => o.ObxEventType == "fss.landing.reconciled.v1")
                .Select(o => o.ObxPayload)
                .ToListAsync(),
            x => x.Contains(uid)
        );
    }

    [Fact]
    public async Task Lot_closes_only_when_fully_sold_or_written_off_and_can_be_reopened_FSSR_014_015()
    {
        var c = await api.ClientAsync("vendedora");
        var fin = await api.ClientAsync("tesouraria");
        // embarcação 2: a 1 tem uma distribuição de resultados aprovada noutro teste, que bloquearia a reabertura (FSSR-015)
        var lot = (
            await (
                await c.PostAsJsonAsync(
                    "/api/v1/fss/landings",
                    new
                    {
                        vesselId = 2,
                        portId = 1,
                        landedAt = DateTime.UtcNow,
                        items = new[] { new { productId = 2, boxes = 5m } },
                    }
                )
            ).Json(HttpStatusCode.Created)
        )["uid"]!.GetValue<string>();
        await (
            await c.PostAsJsonAsync(
                "/api/v1/fss/documents",
                Sale("FR", 2, 3, landing: Guid.Parse(lot))
            )
        ).Json(HttpStatusCode.Created);
        // 2 caixas por vender: não fecha
        var early = await (await c.PostAsync($"/api/v1/fss/landings/{lot}/close", null)).Json(
            HttpStatusCode.UnprocessableEntity
        );
        Assert.Contains("FSSR-014", early.RuleIds());
        await (
            await c.PostAsJsonAsync(
                $"/api/v1/fss/landings/{lot}/movements",
                new
                {
                    productId = 2,
                    type = "LOSS",
                    boxes = 2,
                    reason = "Sem gelo",
                }
            )
        ).Json();
        await (await c.PostAsync($"/api/v1/fss/landings/{lot}/close", null)).Json(
            HttpStatusCode.NoContent
        );
        Assert.Equal(
            "CLOSED",
            (await (await c.GetAsync($"/api/v1/fss/landings/{lot}")).Json())["landing"]![
                "status"
            ]!.GetValue<string>()
        );
        // fechado: sem saídas nem vendas; a vendedora não reabre; o Financeiro reabre com motivo
        var move = await (
            await c.PostAsJsonAsync(
                $"/api/v1/fss/landings/{lot}/movements",
                new
                {
                    productId = 2,
                    type = "DONATION",
                    boxes = 1,
                }
            )
        ).Json(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("FSSR-015", move.RuleIds());
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await c.PostAsJsonAsync(
                    $"/api/v1/fss/landings/{lot}/reopen",
                    new { reason = "Venda esquecida" }
                )
            ).StatusCode
        );
        var noReason = await (
            await fin.PostAsJsonAsync($"/api/v1/fss/landings/{lot}/reopen", new { reason = "" })
        ).Json(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("FSSR-015", noReason.RuleIds());
        await (
            await fin.PostAsJsonAsync(
                $"/api/v1/fss/landings/{lot}/reopen",
                new { reason = "Perda registada por engano" }
            )
        ).Json(HttpStatusCode.NoContent);
        var detail = await (await c.GetAsync($"/api/v1/fss/landings/{lot}")).Json();
        var d = detail["landing"]!;
        Assert.Equal("OPEN", d["status"]!.GetValue<string>());
        // o motivo da reabertura fica no fecho do lote (LOT_CLOSURE, ADR-FSS-02)
        Assert.Contains(detail["closures"]!.AsArray(), x =>
            x!["reopenReason"]?.GetValue<string>() == "Perda registada por engano"
        );
        Assert.Null(d["closedAt"]?.GetValue<DateTime?>());
        var again = await (
            await fin.PostAsJsonAsync(
                $"/api/v1/fss/landings/{lot}/reopen",
                new { reason = "outra vez" }
            )
        ).Json(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("FSSR-015", again.RuleIds());
        await using var sc = api.Services.CreateAsyncScope();
        var db = sc.ServiceProvider.GetRequiredService<HortoGestDbContext>();
        Assert.Contains(
            await db
                .OutboxMessage.Where(o => o.ObxEventType == "fss.landing.reopened.v1")
                .Select(o => o.ObxPayload)
                .ToListAsync(),
            x => x.Contains(lot)
        );
    }

    [Fact]
    public async Task Completed_fishing_event_opens_a_landing_with_onboard_estimate()
    {
        await using var s = api.Services.CreateAsyncScope();
        var db = s.ServiceProvider.GetRequiredService<HortoGestDbContext>();
        var fis = await db
            .Fishing.AsNoTracking()
            .Where(f =>
                f.StatusView!.Status == "COMPLETED" && !db.Landing.Any(l => l.LndFisUid == f.FisUid)
            )
            .OrderBy(f => f.FishingCompletion!.FcmActualReturnAt)
            .FirstAsync();
        HortoGest.Infrastructure.Outbox.Publish(
            db,
            "FPS",
            "fps.fishing.completed.v1",
            new { fisUid = fis.FisUid }
        );
        await db.SaveChangesAsync();
        var dispatcher = api.Services.GetRequiredService<HortoGest.Platform.OutboxDispatcher>();
        while (await dispatcher.DispatchAsync(50) > 0) { }
        var lot = await db
            .Landing.AsNoTracking()
            .Include(l => l.LandingItem)
            .Include(l => l.StatusView)
            .FirstAsync(l => l.LndFisUid == fis.FisUid);
        Assert.Equal("OPEN", lot.StatusView!.Status);
        Assert.Contains(lot.LandingItem, i => i.LniPrdId == 1 && i.LniBoxes > 0);
    }

    // ----------------------------------------------------------------------------------- POS
    private static JsonObject M(
        string table,
        object key,
        char op,
        JsonObject changed,
        int? baseVersion = null
    ) =>
        new()
        {
            ["mutationUid"] = Guid.CreateVersion7().ToString(),
            ["table"] = table,
            ["key"] = key.ToString(),
            ["op"] = op.ToString(),
            ["baseVersion"] = baseVersion,
            ["changed"] = changed.Parent is null ? changed : changed.DeepClone(),
            ["clientAt"] = DateTime.UtcNow,
        };

    private static async Task<JsonArray> Push(HttpClient c, params JsonObject[] ms) =>
        (
            await (
                await c.PostAsJsonAsync(
                    "/api/v1/sync/push",
                    new JsonObject
                    {
                        ["batchUid"] = Guid.CreateVersion7().ToString(),
                        ["mutations"] = new JsonArray(ms),
                    }
                )
            ).Json()
        )["results"]!.AsArray();

    [Fact]
    public async Task Pos_sells_offline_in_contingency_series_and_closes_cash_FSS_RN_003_FSSR_011()
    {
        var pos = await api.ClientAsync("vendedora", DemoSeeder.DemoPosId);
        var reference = await (await pos.GetAsync("/api/v1/sync/reference")).Json();
        var series = reference["series"]!.AsArray();
        Assert.Equal(6, series.Count);
        var cont = series.First(s =>
            s!["docType"]!.GetValue<string>() == "FR" && s["contingency"]!.GetValue<bool>()
        )!;
        Assert.Contains(reference["supervisors"]!.AsArray(), s =>
            s!["username"]!.GetValue<string>() == "direcao"
            && s["pinHash"]!.GetValue<string>().StartsWith("pbkdf2-sha256$")
        );
        Assert.NotEmpty(reference["products"]![0]!["prices"]!.AsArray());
        Assert.Contains(reference["buyers"]!.AsArray(), b =>
            b!["creditAuthorized"]!.GetValue<bool>()
        );
        // um lote aberto com caixas do produto 1 por vender (outros testes criam lotes mais recentes só com outros produtos)
        var lot = reference["stock"]!
            .AsArray()
            .First(b =>
                b!["productId"]!.GetValue<int>() == 1 && b["remaining"]!.GetValue<decimal>() >= 4
            )!["landingUid"]!.GetValue<string>();
        var me = (await (await pos.GetAsync("/auth/me")).Json())["id"]!.GetValue<string>();

        // abrir caixa
        var css = Guid.CreateVersion7();
        var open = await Push(
            pos,
            M(
                "CASH_SESSION",
                css,
                'I',
                new JsonObject
                {
                    ["css_dev_id"] = DemoSeeder.DemoPosId.ToString(),
                    ["css_operator_usr_id"] = me,
                    ["css_opened_at"] = DateTime.UtcNow,
                    ["css_opening_float"] = 20000,
                    ["css_lnd_uid"] = lot,
                }
            )
        );
        Http.Applied(open[0]);
        var dup = await Push(
            pos,
            M(
                "CASH_SESSION",
                Guid.CreateVersion7(),
                'I',
                new JsonObject
                {
                    ["css_dev_id"] = DemoSeeder.DemoPosId.ToString(),
                    ["css_operator_usr_id"] = me,
                    ["css_opened_at"] = DateTime.UtcNow,
                    ["css_opening_float"] = 0,
                }
            )
        );
        Assert.Equal("REJECTED", dup[0]!["status"]!.GetValue<string>());

        // duas vendas em contingência, numeradas e encadeadas no POS (mesmo algoritmo — paridade testada nos vetores)
        var code = cont["code"]!.GetValue<string>();
        var next = cont["nextNo"]!.GetValue<int>();
        var prevHash = cont["lastHash"]!.GetValue<string>();
        JsonObject Doc(int n, out Guid uid, out string hash, decimal qty)
        {
            uid = Guid.CreateVersion7();
            var net = SalesDocumentService.Cents(qty * 35000);
            var tax = Invoicing.TaxCeil(net, 14);
            var signable = DocumentSigning.Signable(
                $"FR {code}/{n}",
                "5417000001",
                "FR",
                SalesDocumentService.LocalDate(DateTime.UtcNow),
                null,
                "AO",
                "Consumidor final",
                new DocumentTotals(net, tax, net + tax)
            );
            hash = DocumentSigning.ChainHash(prevHash, signable);
            prevHash = hash;
            return new JsonObject
            {
                ["docType"] = "FR",
                ["seriesId"] = cont["id"]!.GetValue<int>(),
                ["number"] = n,
                ["contingency"] = true,
                ["landingUid"] = lot,
                ["cashSessionUid"] = css.ToString(),
                ["clientChainHash"] = hash,
                ["issuedAt"] = DateTime.UtcNow,
                ["lines"] = new JsonArray(new JsonObject { ["productId"] = 1, ["quantity"] = qty }),
                ["payments"] = new JsonArray(
                    new JsonObject
                    {
                        ["method"] = "NU",
                        ["amount"] = SalesDocumentService.Kz(net + tax),
                    }
                ),
            };
        }
        var d1 = Doc(next, out var u1, out _, 1);
        var d2 = Doc(next + 1, out var u2, out var h2, 3);
        var skipped = Doc(next + 3, out _, out _, 1);
        var res = await Push(
            pos,
            M("SALES_DOCUMENT", u1, 'I', d1),
            M("SALES_DOCUMENT", u2, 'I', d2),
            M("SALES_DOCUMENT", Guid.CreateVersion7(), 'I', skipped)
        );
        Http.Applied(res[0]);
        Http.Applied(res[1]);
        Assert.Contains(
            "FSSR-004",
            res[2]!["ruleViolations"]!.AsArray().Select(v => v!["ruleId"]!.GetValue<string>())
        ); // número saltado
        Assert.Equal(h2, res[1]!["row"]!["sdc_chain_hash"]!.GetValue<string>());
        Assert.True(res[1]!["row"]!["sdc_is_contingency"]!.GetValue<bool>());
        var again = await Push(pos, M("SALES_DOCUMENT", u1, 'I', d1));
        Http.Applied(again[0]); // reenvio idempotente

        // movimento de caixa e fecho: o servidor recalcula o esperado (FSSR-011)
        Http.Applied(
            (
                await Push(
                    pos,
                    M(
                        "CASH_MOVEMENT",
                        Guid.CreateVersion7(),
                        'I',
                        new JsonObject
                        {
                            ["csm_css_uid"] = css.ToString(),
                            ["csm_direction"] = "OUT",
                            ["csm_amount"] = 5000,
                            ["csm_reason"] = "Gelo para o lote",
                        }
                    )
                )
            )[0]
        );
        var expected = 20000m + 39900m + 119700m - 5000m;
        var cur = (
            await Push(
                pos,
                M(
                    "CASH_SESSION",
                    css,
                    'U',
                    new JsonObject
                    {
                        ["css_status"] = "CLOSED",
                        ["css_counted_cash"] = expected - 2000,
                    },
                    1
                )
            )
        )[0]!;
        Assert.Contains(
            "FSSR-011",
            cur["ruleViolations"]!.AsArray().Select(v => v!["ruleId"]!.GetValue<string>())
        );
        var closed = (
            await Push(
                pos,
                M(
                    "CASH_SESSION",
                    css,
                    'U',
                    new JsonObject
                    {
                        ["css_status"] = "CLOSED",
                        ["css_counted_cash"] = expected - 2000,
                        ["css_remarks"] = "Troco dado a mais a uma peixeira",
                    },
                    1
                )
            )
        )[0]!;
        Http.Applied(closed);
        Assert.Equal(expected, closed["row"]!["css_expected_cash"]!.GetValue<decimal>());
        Assert.Equal(-2000m, closed["row"]!["css_difference"]!.GetValue<decimal>());

        var fin = await api.ClientAsync("tesouraria");
        var summary = await (await fin.GetAsync($"/api/v1/fss/cash-sessions/{css}")).Json();
        Assert.Equal(2, summary["documents"]!.AsArray().Count);
        await (
            await fin.PostAsJsonAsync(
                $"/api/v1/fss/cash-sessions/{css}/verify",
                new { remarks = "Conferido" }
            )
        ).Json(HttpStatusCode.NoContent);
        var pull = await (await pos.GetAsync("/api/v1/sync/pull?since=0&limit=1000")).Json();
        Assert.Contains(pull["changes"]!.AsArray(), ch =>
            ch!["table"]!.GetValue<string>() == "SALES_DOCUMENT"
            && ch["row"]!["sdc_uid"]!.GetValue<string>() == u2.ToString()
        );
    }

    [Fact]
    public async Task Contingency_credit_sale_over_limit_is_recorded_and_flagged()
    {
        var pos = await api.ClientAsync("vendedora", DemoSeeder.DemoPosId);
        var reference = await (await pos.GetAsync("/api/v1/sync/reference")).Json();
        var cont = reference["series"]!
            .AsArray()
            .First(s =>
                s!["docType"]!.GetValue<string>() == "FT" && s["contingency"]!.GetValue<bool>()
            )!;
        var uid = Guid.CreateVersion7();
        var res = (
            await Push(
                pos,
                M(
                    "SALES_DOCUMENT",
                    uid,
                    'I',
                    new JsonObject
                    {
                        ["docType"] = "FT",
                        ["seriesId"] = cont["id"]!.GetValue<int>(),
                        ["number"] = cont["nextNo"]!.GetValue<int>(),
                        ["contingency"] = true,
                        ["buyerUid"] = Esperanca.ToString(), // comprador próprio: não depende da ordem dos testes
                        ["lines"] = new JsonArray(
                            new JsonObject { ["productId"] = 1, ["quantity"] = 25 }
                        ), // 25 × 35 000 × 1,14 = 997 500 > 800 000
                    }
                )
            )
        )[0]!;
        Http.Applied(res);
        var notes = await (
            await (await api.ClientAsync("tesouraria")).GetAsync("/api/v1/plt/notifications")
        ).Json();
        Assert.Contains(notes["items"]!.AsArray(), n =>
            n!["body"]!.GetValue<string>().Contains("FSSR-002")
        );
    }

    // ----------------------------------------------------------------------------------- AGT e SAF-T
    [Fact]
    public async Task Agt_submission_validates_documents_and_flags_rejections_FSSR_005()
    {
        var c = await api.ClientAsync("vendedora");
        var bad = await (
            await c.PostAsJsonAsync(
                "/api/v1/fss/documents",
                new
                {
                    uid = Guid.CreateVersion7(),
                    docType = "FR",
                    customerTaxId = "000000000",
                    customerName = "NIF inválido (teste)",
                    lines = new[] { new { productId = 2, quantity = 1 } },
                }
            )
        ).Json(HttpStatusCode.Created);
        var admin = await api.ClientAsync("admin");
        var run = await (await admin.PostAsync("/api/v1/fss/agt/run", null)).Json();
        Assert.Equal("SIMULATOR", run["mode"]!.GetValue<string>());
        Assert.True(run["sent"]!.GetValue<int>() > 0);
        await (await admin.PostAsync("/api/v1/fss/agt/run", null)).Json(); // nova consulta de estado
        var st = await (await admin.GetAsync("/api/v1/fss/agt")).Json();
        Assert.Contains(st["documents"]!.AsArray(), x =>
            x!["status"]!.GetValue<string>() == "VALID"
        );
        Assert.Contains(st["rejected"]!.AsArray(), x =>
            x!["uid"]!.GetValue<string>() == bad["document"]!["uid"]!.GetValue<string>()
        );
        var doc = await (
            await c.GetAsync($"/api/v1/fss/documents/{bad["document"]!["uid"]}")
        ).Json();
        Assert.Equal("INVALID", doc["document"]!["agtStatus"]!.GetValue<string>());
        Assert.Equal("E40", doc["document"]!["agt"]![0]!["errorCode"]!.GetValue<string>());
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await c.PostAsync("/api/v1/fss/agt/run", null)).StatusCode
        );
    }

    [Fact]
    public async Task Saft_export_contains_invoices_payments_and_totals_FSS_RF_015()
    {
        var admin = await api.ClientAsync("admin");
        var from = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-60));
        var to = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
        var res = await admin.GetAsync(
            $"/api/v1/fss/saft?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}"
        );
        Assert.True(res.StatusCode == HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
        Assert.Equal("application/xml", res.Content.Headers.ContentType!.MediaType);
        var xml = XDocument.Parse(await res.Content.ReadAsStringAsync());
        XNamespace ns = SaftExporter.Ns;
        Assert.Equal(
            "5417000001",
            xml.Root!.Element(ns + "Header")!.Element(ns + "TaxRegistrationNumber")!.Value
        );
        var sales = xml.Root.Element(ns + "SourceDocuments")!.Element(ns + "SalesInvoices")!;
        var invoices = sales.Elements(ns + "Invoice").ToList();
        Assert.Equal(int.Parse(sales.Element(ns + "NumberOfEntries")!.Value), invoices.Count);
        Assert.Contains(invoices, i => i.Element(ns + "InvoiceType")!.Value == "FT");
        Assert.All(invoices, i => Assert.NotEmpty(i.Elements(ns + "Line")));
        Assert.NotEmpty(
            xml.Root.Element(ns + "SourceDocuments")!
                .Element(ns + "Payments")!
                .Elements(ns + "Payment")
        );
        Assert.Contains(xml.Root.Element(ns + "MasterFiles")!.Elements(ns + "Customer"), cu =>
            cu.Element(ns + "CustomerID")!.Value == "C0001"
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await (await api.ClientAsync("vendedora")).GetAsync(
                    $"/api/v1/fss/saft?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}"
                )
            ).StatusCode
        );
    }

    [Fact]
    public async Task Reports_summary_sales_and_cash_journal_FSS_RF_007()
    {
        var c = await api.ClientAsync("vendedora");
        var s = await (await c.GetAsync("/api/v1/fss/reports/summary")).Json();
        Assert.True(s["receivables"]!["open"]!.GetValue<decimal>() > 0);
        var from = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-60));
        var to = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
        var byBuyer = (
            await (
                await c.GetAsync(
                    $"/api/v1/fss/reports/sales?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&groupBy=buyer"
                )
            ).Json()
        ).AsArray();
        Assert.Contains(byBuyer, r => r!["key"]!.GetValue<string>() == "Maria José Kiala");
        var aging = (await (await c.GetAsync("/api/v1/fss/reports/aging")).Json()).AsArray();
        Assert.Contains(aging, a => a!["buyCode"]!.GetValue<string>() == "C0001");
        var balance = await (
            await c.GetAsync(
                $"/api/v1/fss/reports/balance?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}"
            )
        ).Json();
        Assert.True(balance["cashSales"]!.GetValue<decimal>() > 0);
    }
}
