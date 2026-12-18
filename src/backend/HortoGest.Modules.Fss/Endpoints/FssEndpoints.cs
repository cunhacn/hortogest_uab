/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Security.Claims;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Modules.Fss.Agt;
using HortoGest.Modules.Fss.Contracts;
using HortoGest.Modules.Fss.Services;
using HortoGest.Platform.Http;
using HortoGest.Platform.Http.Contracts;
using HortoGest.Platform.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fss.Endpoints;

/// <summary>Endpoints do FSS (cap. 9 da especificação): compradores, produtos e preços, desembarques, documentos, recebimentos, caixa, séries, AGT, SAF-T, relatórios.</summary>
public static class FssEndpoints
{
    public static IssueContext Ctx(ClaimsPrincipal u) =>
        new(
            u.UserId() ?? throw new UnauthorizedAccessException(),
            null,
            u.FindAll(ClaimTypes.Role).Select(c => c.Value).ToHashSet()
        );

    public static void MapFssEndpoints(this IEndpointRouteBuilder app)
    {
        MapBuyers(app);
        MapCatalog(app);
        MapLandings(app);
        MapDocuments(app);
        MapCash(app);
        MapFiscal(app);
        MapReports(app);
    }

    // ================================================================================= compradores (FSS-RF-001, 006, 013)
    private static void MapBuyers(IEndpointRouteBuilder app)
    {
        var g = app.MapApiGroup("/fss/buyers", "FSS — Compradores")
            .RequireAuthorization(Policies.FssRead);
        g.MapGet(
            "/",
            async (
                HortoGestDbContext db,
                SystemParameters par,
                string? q,
                bool? credit,
                string? status
            ) =>
            {
                var hasQ = !string.IsNullOrWhiteSpace(q);
                var pattern = (q ?? "").ToLowerInvariant();
                var onlyCredit = credit == true;
                var hasStatus = !string.IsNullOrWhiteSpace(status);
                var days = await par.IntAsync("FSS_CREDIT_BLOCK_OVERDUE_DAYS", 15);
                var blocked = status == "BLOCKED";
                var query = Views.BuyerCredit(db, days, b =>
                    (
                        !hasQ
                        || b.BuyFullName.ToLower().Contains(pattern)
                        || (b.BuyNickname ?? "").ToLower().Contains(pattern)
                        || b.BuyCode == q
                        || b.BuyTaxId == q
                        || b.BuyPhone1 == q
                    )
                    && (!onlyCredit || b.CreditView!.CreditAuthorized)
                    && (
                        !hasStatus
                        || db.VwOpenItems.Any(o => o.BuyUid == b.BuyUid && o.DaysOverdue > days)
                            == blocked
                    )
                );
                return Results.Ok(await query.Take(500).ToListAsync());
            }
        );
        g.MapGet("/{uid:guid}", async (Guid uid, HortoGestDbContext db, SystemParameters par) =>
        {
            var b = await Views
                .BuyerCredit(db, await par.IntAsync("FSS_CREDIT_BLOCK_OVERDUE_DAYS", 15), x =>
                    x.BuyUid == uid
                )
                .FirstOrDefaultAsync();
            if (b is null)
                return Problems.NotFound("Comprador");
            var raw = await db
                .Buyer.AsNoTracking()
                .Where(x => x.BuyUid == uid)
                .Select(x => new
                {
                    sex = x.BuySex,
                    idDocumentTypeId = x.BuyIdtId,
                    phone2 = x.BuyPhone2,
                    subdivision = x.BuySubCode,
                    companyId = x.BuyCpyId,
                    creditAuthorizedBy = x.CreditView!.AuthorizedBy == null
                        ? null
                        : db
                            .AppUser.Where(u => u.UsrId == x.CreditView.AuthorizedBy)
                            .Select(u => u.UsrDisplayName)
                            .FirstOrDefault(),
                    creditAuthorizedAt = x.CreditView.AuthorizedAt,
                    createdAt = x.BuyCreatedAt,
                })
                .FirstAsync();
            return Results.Ok(new { buyer = b, extra = raw });
        });
        var w = g.MapGroup("").RequireAuthorization(Policies.FssSell);
        w.MapPost("/", async (BuyerInput i, BuyerService buyers) =>
        {
            var b = new Buyer { BuyUid = i.Uid ?? Guid.CreateVersion7() };
            Apply(b, i);
            await buyers.CreateAsync(b);
            return Results.Created(
                $"/api/v1/fss/buyers/{b.BuyUid}",
                new { uid = b.BuyUid, code = b.BuyCode }
            );
        });
        w.MapPut(
            "/{uid:guid}",
            async (
                Guid uid,
                BuyerInput i,
                HttpRequest req,
                HortoGestDbContext db,
                BuyerService buyers
            ) =>
            {
                var b = await db.Buyer.FindAsync(uid);
                if (b is null)
                    return Problems.NotFound("Comprador");
                if (req.IfMatch() is { } ver)
                    db.Entry(b).Property(x => x.BuyRowVersion).OriginalValue = ver;
                Apply(b, i);
                await buyers.CommitAsync();
                return Results.Ok(new { uid, rowVersion = b.BuyRowVersion });
            }
        );
        // UC-FSS-09a: autorização de crédito (identificação e limite positivo: regra FSSR-012, BuyerCreditRules)
        g.MapPost(
                "/{uid:guid}/credit",
                async (Guid uid, CreditInput i, BuyerCreditService credits, ClaimsPrincipal user) =>
                {
                    var c = await credits.AuthorizeAsync(
                        uid,
                        i.Authorized,
                        i.Limit,
                        i.TermDays,
                        user.UserId()
                    );
                    return Results.Ok(
                        new
                        {
                            uid,
                            authorized = c.BcrCreditLimit > 0,
                            limit = c.BcrCreditLimit,
                            termDays = c.BcrTermDays,
                        }
                    );
                }
            )
            .RequireAuthorization(Policies.FssCredit);
        // o bloqueio por dívida vencida é calculado (FSSR-003); bloquear à mão é suspender o crédito (UC-FSS-09a)
        g.MapPost(
                "/{uid:guid}/status/{status}",
                async (Guid uid, string status, BuyerCreditService credits, ClaimsPrincipal user) =>
                {
                    if (status is not ("ACTIVE" or "BLOCKED"))
                        return Problems.Rule("FSS-RF-006", "Estado inválido.");
                    if (status == "ACTIVE")
                        return Problems.Rule(
                            "FSS-RF-006",
                            "O comprador fica desbloqueado quando regulariza a dívida vencida; para repor o crédito, autorize-o de novo."
                        );
                    await credits.AuthorizeAsync(
                        uid,
                        false,
                        0,
                        0,
                        user.UserId(),
                        "Crédito suspenso pelo Financeiro"
                    );
                    return Results.NoContent();
                }
            )
            .RequireAuthorization(Policies.FssFinance);
        g.MapGet("/{uid:guid}/statement", async (Guid uid, HortoGestDbContext db, DateOnly? from) =>
        {
            var since = from ?? DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-6));
            var docs = await db
                .SalesDocument.AsNoTracking()
                .Where(d =>
                    d.SdcBuyUid == uid
                    && d.SdcDocumentDate >= since
                    && d.StatusView!.DocStatus == "N"
                )
                .OrderBy(d => d.SdcSystemEntryAt)
                .Select(d => new
                {
                    uid = d.SdcUid,
                    SdcDocumentNo = d.StatusView!.DocumentNo,
                    d.SdcDocType,
                    d.SdcDocumentDate,
                    d.SdcDueDate,
                    d.SdcPaymentTerms,
                    d.SdcGrossTotal,
                })
                .ToListAsync();
            long balance = 0;
            var movements = docs.Select(d =>
                {
                    var debit =
                        d.SdcPaymentTerms == "CREDIT" && d.SdcDocType is "FT" or "ND"
                            ? d.SdcGrossTotal
                            : 0;
                    var creditAmt =
                        d.SdcDocType is "RC" || (d.SdcDocType == "NC") ? d.SdcGrossTotal : 0;
                    balance += SalesDocumentService.Cents(debit - creditAmt);
                    return new
                    {
                        d.uid,
                        documentNo = d.SdcDocumentNo,
                        type = d.SdcDocType,
                        date = d.SdcDocumentDate,
                        dueDate = d.SdcDueDate,
                        debit,
                        credit = creditAmt,
                        balance = SalesDocumentService.Kz(balance),
                    };
                })
                .Where(x => x.debit != 0 || x.credit != 0)
                .ToList();
            var open = await db
                .VwOpenItems.AsNoTracking()
                .Where(o => o.BuyUid == uid)
                .OrderBy(o => o.SdcDueDate)
                .Select(o => new
                {
                    uid = o.SdcUid,
                    documentNo = o.SdcDocumentNo,
                    date = o.SdcDocumentDate,
                    dueDate = o.SdcDueDate,
                    gross = o.SdcGrossTotal,
                    paid = o.PaidAmount,
                    credited = o.CreditedAmount,
                    open = o.OpenAmount,
                    daysOverdue = o.DaysOverdue,
                })
                .ToListAsync();
            var aging = await db
                .VwReceivablesAging.AsNoTracking()
                .FirstOrDefaultAsync(a => a.BuyUid == uid);
            return Results.Ok(
                new
                {
                    movements,
                    openItems = open,
                    aging,
                }
            );
        });
    }

    private static void Apply(Buyer b, BuyerInput i)
    {
        b.BuyFullName = i.FullName?.Trim() ?? "";
        b.BuyNickname = i.Nickname;
        b.BuySex = i.Sex;
        b.BuyTaxId = string.IsNullOrWhiteSpace(i.TaxId) ? null : i.TaxId.Trim();
        b.BuyIdtId = i.IdDocumentTypeId;
        b.BuyIdDocNo = i.IdDocNo;
        b.BuyPhone1 = string.IsNullOrWhiteSpace(i.Phone1) ? null : i.Phone1;
        b.BuyPhone2 = string.IsNullOrWhiteSpace(i.Phone2) ? null : i.Phone2;
        b.BuyMarketName = i.MarketName;
        b.BuySubCode = i.Subdivision;
        b.BuyCpyId = i.CompanyId;
        b.BuyIsActive = i.IsActive;
    }

    // ================================================================================= produtos e preços (FSS-RF-009)
    private static void MapCatalog(IEndpointRouteBuilder app)
    {
        var g = app.MapApiGroup("/fss/products", "FSS — Produtos e preços")
            .RequireAuthorization(Policies.FssRead);
        g.MapGet("/", async (HortoGestDbContext db, Guid? landingUid) =>
        {
            var now = DateTime.UtcNow;
            return Results.Ok(
                await db
                    .Product.AsNoTracking()
                    .OrderBy(p => p.PrdName)
                    .Select(p => new
                    {
                        id = p.PrdId,
                        code = p.PrdCode,
                        name = p.PrdName,
                        fishId = p.PrdFshId,
                        fish = p.PrdFsh != null ? p.PrdFsh.FshNamePt : null,
                        presentation = p.PrdPresentation,
                        uomCode = p.PrdUomCode,
                        nominalWeightKg = p.PrdNominalWeightKg,
                        taxRateId = p.PrdTxrId,
                        taxCode = p.PrdTxr.TxrTaxCode,
                        taxPercent = p.PrdTxr.TxrPercentage,
                        exemptionCode = p.PrdTxeCode,
                        isActive = p.PrdIsActive,
                        rowVersion = p.PrdRowVersion,
                        price = p
                            .ProductPrice.Where(x =>
                                !x.PrcIsDeleted
                                && x.PrcValidFrom <= now
                                && (x.PrcValidTo == null || x.PrcValidTo > now)
                                && (x.PrcLndUid == null || x.PrcLndUid == landingUid)
                            )
                            .OrderByDescending(x => x.PrcLndUid != null)
                            .ThenByDescending(x => x.PrcValidFrom)
                            .Select(x => new
                            {
                                uid = x.PrcUid,
                                unitPrice = x.PrcUnitPrice,
                                minUnitPrice = x.PrcMinUnitPrice,
                                validFrom = x.PrcValidFrom,
                                landingUid = x.PrcLndUid,
                            })
                            .FirstOrDefault(),
                    })
                    .ToListAsync()
            );
        });
        var w = g.MapGroup("").RequireAuthorization(Policies.FssCredit);
        w.MapPost("/", async (ProductInput i, ProductService products) =>
        {
            var p = new Product();
            ApplyProduct(p, i);
            await products.AddAsync(p);
            return Results.Created($"/api/v1/fss/products/{p.PrdId}", new { id = p.PrdId });
        });
        w.MapPut(
            "/{id:int}",
            async (int id, ProductInput i, HortoGestDbContext db, ProductService products) =>
            {
                var p = await db.Product.FindAsync(id);
                if (p is null)
                    return Problems.NotFound("Produto");
                ApplyProduct(p, i);
                await products.CommitAsync();
                return Results.NoContent();
            }
        );

        var pr = app.MapApiGroup("/fss/prices", "FSS — Produtos e preços")
            .RequireAuthorization(Policies.FssRead);
        pr.MapGet("/", async (HortoGestDbContext db, int? productId) =>
            Results.Ok(
                await db
                    .ProductPrice.AsNoTracking()
                    .Where(p => !p.PrcIsDeleted && (productId == null || p.PrcPrdId == productId))
                    .OrderByDescending(p => p.PrcValidFrom)
                    .Take(200)
                    .Select(p => new
                    {
                        uid = p.PrcUid,
                        productId = p.PrcPrdId,
                        product = p.PrcPrd.PrdName,
                        unitPrice = p.PrcUnitPrice,
                        minUnitPrice = p.PrcMinUnitPrice,
                        validFrom = p.PrcValidFrom,
                        validTo = p.PrcValidTo,
                        landingUid = p.PrcLndUid,
                        landing = p.PrcLndU != null ? p.PrcLndU.LndCode : null,
                    })
                    .ToListAsync()
            )
        );
        pr.MapPost("/", async (PriceInput i, ProductService products) =>
            {
                // preços não negativos e mínimo até ao preço de venda: regra FSS-RF-009 (ProductPriceRules)
                var p = await products.SetPriceAsync(i);
                return Results.Created($"/api/v1/fss/prices/{p.PrcUid}", new { uid = p.PrcUid });
            })
            .RequireAuthorization(Policies.FssCredit);
    }

    private static void ApplyProduct(Product p, ProductInput i)
    {
        p.PrdCode = i.Code;
        p.PrdName = i.Name;
        p.PrdFshId = i.FishId;
        p.PrdPresentation = i.Presentation;
        p.PrdUomCode = i.UomCode;
        p.PrdNominalWeightKg = i.NominalWeightKg;
        p.PrdTxrId = i.TaxRateId;
        p.PrdTxeCode = string.IsNullOrWhiteSpace(i.ExemptionCode) ? null : i.ExemptionCode;
        p.PrdIsActive = i.IsActive;
    }

    // ================================================================================= desembarques e stock (FSS-RF-008, 014)
    private static void MapLandings(IEndpointRouteBuilder app)
    {
        var g = app.MapApiGroup("/fss/landings", "FSS — Desembarques")
            .RequireAuthorization(Policies.FssRead);
        g.MapGet("/", async (HortoGestDbContext db, string? status, DateTime? from, DateTime? to) =>
        {
            var q = db.Landing.AsNoTracking().Where(l => !l.LndIsDeleted);
            if (!string.IsNullOrWhiteSpace(status))
                q = q.Where(l => l.StatusView!.Status == status);
            if (from is not null)
                q = q.Where(l => l.LndLandedAt >= from.Value.ToUniversalTime());
            if (to is not null)
                q = q.Where(l => l.LndLandedAt < to.Value.ToUniversalTime());
            return Results.Ok(
                await q.OrderByDescending(l => l.LndLandedAt)
                    .Take(300)
                    .Select(l => new
                    {
                        uid = l.LndUid,
                        code = l.LndCode,
                        status = l.StatusView!.Status,
                        landedAt = l.LndLandedAt,
                        vessel = l.LndVsl != null ? l.LndVsl.VslName : null,
                        port = l.LndPor.PorName,
                        fishingUid = l.LndFisUid,
                        fishingCode = l.LndFisU != null ? l.LndFisU.FisCode : null,
                        landedBoxes = l.LandingItem.Where(i => !i.LniIsDeleted)
                            .Sum(i => (decimal?)i.LniBoxes)
                            ?? 0,
                        soldBoxes = db.VwLandingBalance.Where(b => b.LndUid == l.LndUid)
                            .Sum(b => b.SoldBoxes)
                            ?? 0,
                        otherBoxes = db
                            .VwLandingBalance.Where(b => b.LndUid == l.LndUid)
                            .Sum(b =>
                                (b.CrewBoxes ?? 0) + (b.SupportBoatBoxes ?? 0) + (b.OtherBoxes ?? 0)
                            ),
                        salesTotal = l.SalesDocument.Where(d =>
                                d.StatusView!.DocStatus == "N"
                                && (d.SdcDocType == "FT" || d.SdcDocType == "FR")
                            )
                            .Sum(d => (decimal?)d.SdcGrossTotal)
                            ?? 0,
                    })
                    .ToListAsync()
            );
        });
        g.MapGet("/{uid:guid}", async (Guid uid, HortoGestDbContext db) =>
        {
            var l = await db
                .Landing.AsNoTracking()
                .Where(x => x.LndUid == uid)
                .Select(x => new
                {
                    uid = x.LndUid,
                    code = x.LndCode,
                    status = x.StatusView!.Status,
                    landedAt = x.LndLandedAt,
                    closedAt = x.StatusView.ClosedAt,
                    remarks = x.LndRemarks,
                    vesselId = x.LndVslId,
                    vessel = x.LndVsl != null ? x.LndVsl.VslName : null,
                    portId = x.LndPorId,
                    port = x.LndPor.PorName,
                    fishingUid = x.LndFisUid,
                    fishingCode = x.LndFisU != null ? x.LndFisU.FisCode : null,
                    rowVersion = x.LndRowVersion,
                })
                .FirstOrDefaultAsync();
            if (l is null)
                return Problems.NotFound("Desembarque");
            var products = await db
                .Product.AsNoTracking()
                .ToDictionaryAsync(p => p.PrdId, p => p.PrdName);
            var balance = (
                await db.VwLandingBalance.AsNoTracking().Where(b => b.LndUid == uid).ToListAsync()
            )
                .Select(b => new
                {
                    productId = b.PrdId,
                    product = products.GetValueOrDefault(b.PrdId ?? 0),
                    landed = b.LandedBoxes,
                    sold = b.SoldBoxes,
                    crewShare = b.CrewBoxes,
                    supportBoats = b.SupportBoatBoxes,
                    other = b.OtherBoxes,
                    remaining = b.RemainingBoxes,
                })
                .ToList();
            var items = await db
                .LandingItem.AsNoTracking()
                .Where(i => i.LniLndUid == uid && !i.LniIsDeleted)
                .Select(i => new
                {
                    uid = i.LniUid,
                    productId = i.LniPrdId,
                    product = i.LniPrd.PrdName,
                    boxes = i.LniBoxes,
                    weightKg = i.LniWeightKg,
                    grade = i.LniFreshnessGrade,
                })
                .ToListAsync();
            var movements = await db
                .LotClosureItem.AsNoTracking()
                .Where(m => m.LciLndUid == uid && !m.LciIsDeleted)
                .OrderBy(m => m.LciOccurredAt)
                .Select(m => new
                {
                    uid = m.LciUid,
                    type = m.LciItemType,
                    product = m.LciPrd.PrdName,
                    boxes = m.LciBoxes,
                    reason = m.LciReason,
                    at = m.LciOccurredAt,
                    employee = m.LciEmp != null ? m.LciEmp.EmpFullName : null,
                })
                .ToListAsync();
            var sales = await db
                .SalesDocument.AsNoTracking()
                .Where(d => d.SdcLndUid == uid && d.SdcDocType != "RC")
                .OrderBy(d => d.SdcSystemEntryAt)
                .Select(d => new
                {
                    uid = d.SdcUid,
                    documentNo = d.StatusView!.DocumentNo,
                    type = d.SdcDocType,
                    status = d.StatusView.DocStatus,
                    customer = d.SdcCustomerName,
                    grossTotal = d.SdcGrossTotal,
                    at = d.SdcSystemEntryAt,
                })
                .ToListAsync();
            var closures = await db
                .LotClosure.AsNoTracking()
                .Where(c => c.LclLndUid == uid)
                .OrderBy(c => c.LclClosedAt)
                .Select(c => new
                {
                    uid = c.LclUid,
                    closedAt = c.LclClosedAt,
                    reopenedAt = c.LclReopenedAt,
                    reopenReason = c.LclReopenReason,
                    reopenedBy = c.LclReopenedAt == null
                        ? null
                        : db
                            .AppUser.Where(u => u.UsrId == c.LclUpdatedBy)
                            .Select(u => u.UsrDisplayName)
                            .FirstOrDefault(),
                })
                .ToListAsync();
            var reconciliation = await db
                .LotReconciliation.AsNoTracking()
                .Where(r => r.LrcLndUid == uid)
                .Select(r => new
                {
                    fishingUid = r.LrcFisUid,
                    reconciledAt = r.LrcReconciledAt,
                    landed = r.LrcLandedBoxes,
                    accounted = r.LrcAccountedBoxes,
                    difference = r.LrcDifferenceBoxes,
                })
                .FirstOrDefaultAsync();
            var estimate = l.fishingUid is { } f
                ? (
                    await db
                        .FishingTanksVolumes.AsNoTracking()
                        .Where(t => t.FtvFisUid == f && !t.FtvIsDeleted)
                        .Include(t => t.FtvFsh)
                        .ToListAsync()
                )
                    .GroupBy(t => t.FtvFsh.FshNamePt)
                    .Select(gr => new
                    {
                        fish = gr.Key,
                        boxes = gr.Sum(t => t.FtvEstimatedBoxes),
                        kg = gr.Sum(t => t.FtvEstimatedWeightKg),
                    })
                    .ToList()
                : null;
            return Results.Ok(
                new
                {
                    landing = l,
                    items,
                    balance,
                    movements,
                    sales,
                    estimate,
                    closures,
                    reconciliation,
                }
            );
        });
        var w = g.MapGroup("").RequireAuthorization(Policies.FssSell);
        w.MapPost("/", async (LandingInput i, HortoGestDbContext db, LandingService svc) =>
            Results.Created("", await svc.CreateAsync(i))
        );
        w.MapPut(
            "/{uid:guid}/items",
            async (Guid uid, IReadOnlyList<LandingItemInput> items, LandingService svc) =>
            {
                await svc.SetItemsAsync(uid, items);
                return Results.NoContent();
            }
        );
        // UC-FSS-15: saídas que não são vendas, fecho e reabertura (FSSR-007, 014, 015)
        w.MapPost(
            "/{uid:guid}/movements",
            async (Guid uid, MovementInput i, LotClosureService lots) =>
                Results.Ok(new { uid = await lots.AddItemAsync(uid, i) })
        );
        w.MapPost(
            "/{uid:guid}/close",
            async (Guid uid, LotClosureService lots, ClaimsPrincipal user) =>
            {
                await lots.CloseAsync(uid, user.UserId());
                return Results.NoContent();
            }
        );
        // UC-FSS-10: reconciliação com a pesca
        g.MapPost(
                "/{uid:guid}/reconcile",
                async (
                    Guid uid,
                    ReconcileInput i,
                    LotReconciliationService svc,
                    ClaimsPrincipal user
                ) => Results.Ok(await svc.ReconcileAsync(uid, i.FishingUid, user.UserId()))
            )
            .RequireAuthorization(Policies.FssFinance);
        g.MapPost(
                "/{uid:guid}/reopen",
                async (Guid uid, ReopenInput i, LotClosureService lots, ClaimsPrincipal user) =>
                {
                    await lots.ReopenAsync(uid, i.Reason, user.UserId()!.Value);
                    return Results.NoContent();
                }
            )
            .RequireAuthorization(Policies.FssFinance);
    }

    // ================================================================================= documentos e recebimentos (FSS-RF-002..006, 011, 012, 016)
    private static void MapDocuments(IEndpointRouteBuilder app)
    {
        var g = app.MapApiGroup("/fss/documents", "FSS — Documentos")
            .RequireAuthorization(Policies.FssRead);
        g.MapGet(
            "/",
            async (
                HortoGestDbContext db,
                string? type,
                string? status,
                string? agt,
                DateOnly? from,
                DateOnly? to,
                Guid? buyerUid,
                string? q,
                int page = 1,
                int size = 50
            ) =>
            {
                var query = db.SalesDocument.AsNoTracking().AsQueryable();
                if (!string.IsNullOrWhiteSpace(type))
                    query = query.Where(d => d.SdcDocType == type);
                if (status is "N" or "A")
                    query = query.Where(d => d.StatusView!.DocStatus == status);
                if (!string.IsNullOrWhiteSpace(agt))
                    query = query.Where(d => d.StatusView!.AgtStatus == agt);
                if (from is not null)
                    query = query.Where(d => d.SdcDocumentDate >= from);
                if (to is not null)
                    query = query.Where(d => d.SdcDocumentDate <= to);
                if (buyerUid is not null)
                    query = query.Where(d => d.SdcBuyUid == buyerUid);
                if (!string.IsNullOrWhiteSpace(q))
                    query = query.Where(d =>
                        d.StatusView!.DocumentNo!.ToLower().Contains(q!.ToLower())
                        || d.SdcCustomerName.ToLower().Contains(q!.ToLower())
                    );
                size = Math.Clamp(size, 1, 200);
                var total = await query.CountAsync();
                var items = await query
                    .OrderByDescending(d => d.SdcSystemEntryAt)
                    .Skip((Math.Max(page, 1) - 1) * size)
                    .Take(size)
                    .Select(d => new
                    {
                        uid = d.SdcUid,
                        documentNo = d.StatusView!.DocumentNo,
                        type = d.SdcDocType,
                        status = d.StatusView.DocStatus,
                        agtStatus = d.StatusView.AgtStatus,
                        date = d.SdcDocumentDate,
                        at = d.SdcSystemEntryAt,
                        customer = d.SdcCustomerName,
                        buyerUid = d.SdcBuyUid,
                        paymentTerms = d.SdcPaymentTerms,
                        dueDate = d.SdcDueDate,
                        grossTotal = d.SdcGrossTotal,
                        contingency = d.StatusView.IsContingency == true,
                        landing = d.SdcLndU != null ? d.SdcLndU.LndCode : null,
                        operatorName = d.SdcOperatorUsr.UsrDisplayName,
                    })
                    .ToListAsync();
                return Results.Ok(new Page<object>(items, total));
            }
        );
        g.MapGet("/{uid:guid}", async (Guid uid, HortoGestDbContext db, SystemParameters par) =>
            await Views.DocumentAsync(db, par, uid) is { } v
                ? Results.Ok(v)
                : Problems.NotFound("Documento")
        );
        // UC-FSS-14: impressão (a partir da segunda é uma 2.ª via)
        g.MapPost(
            "/{uid:guid}/print",
            async (Guid uid, PrintService prints, ClaimsPrincipal user) =>
            {
                var c = await prints.RecordAsync(uid, user.UserId(), "WEB");
                return Results.Ok(
                    new { printCount = c, copyLabel = c <= 1 ? "Original" : $"{c}.ª via" }
                );
            }
        );
        var w = g.MapGroup("").RequireAuthorization(Policies.FssSell);
        w.MapPost(
            "/",
            async (
                IssueRequest r,
                DocumentIssueRouter svc,
                HortoGestDbContext db,
                SystemParameters par,
                ClaimsPrincipal user
            ) =>
            {
                var (uid, existed, warnings) = await svc.IssueAsync(
                    r with
                    {
                        Contingency = false,
                    },
                    Ctx(user)
                );
                var view = await Views.DocumentAsync(db, par, uid);
                return existed
                    ? Results.Ok(view)
                    : Results.Created($"/api/v1/fss/documents/{uid}", view);
            }
        );
        g.MapPost(
                "/{uid:guid}/cancel",
                async (
                    Guid uid,
                    CancelDocInput i,
                    DocumentCancellationService svc,
                    ClaimsPrincipal user
                ) =>
                {
                    await svc.CancelAsync(uid, i.Reason, user.UserId()!.Value);
                    return Results.NoContent();
                }
            )
            .RequireAuthorization(Policies.FssFinance);
        g.MapPost(
                "/{uid:guid}/credit-note",
                async (
                    Guid uid,
                    CreditNoteInput i,
                    AdjustmentNoteService svc,
                    HortoGestDbContext db,
                    SystemParameters par,
                    ClaimsPrincipal user
                ) =>
                {
                    var lines = await db
                        .SalesDocumentLine.AsNoTracking()
                        .Where(l => l.SdlSdcUid == uid)
                        .OrderBy(l => l.SdlLineNo)
                        .ToListAsync();
                    if (lines.Count == 0)
                        return Problems.NotFound("Documento");
                    var req = (
                        i.Lines is { Count: > 0 }
                            ? i.Lines.Select(x =>
                                (Line: lines.First(l => l.SdlUid == x.LineUid), x.Quantity)
                            )
                            : lines.Select(l => (Line: l, Quantity: l.SdlQuantity))
                    )
                        .Select(x => new LineRequest(
                            x.Line.SdlPrdId,
                            x.Quantity,
                            x.Line.SdlUnitPrice,
                            0,
                            ReferenceLineUid: x.Line.SdlUid
                        ))
                        .ToList();
                    var (nc, _, _) = await svc.IssueAsync(
                        new IssueRequest(
                            i.Uid,
                            "NC",
                            req,
                            ReferenceDocumentUid: uid,
                            Reason: i.Reason
                        ),
                        Ctx(user)
                    );
                    return Results.Created(
                        $"/api/v1/fss/documents/{nc}",
                        await Views.DocumentAsync(db, par, nc)
                    );
                }
            )
            .RequireAuthorization(Policies.FssFinance);

        var p = app.MapApiGroup("/fss/payments", "FSS — Recebimentos")
            .RequireAuthorization(Policies.FssRead);
        p.MapGet("/", async (HortoGestDbContext db, DateOnly? from, DateOnly? to, Guid? buyerUid) =>
        {
            var q = db.Payment.AsNoTracking().AsQueryable();
            if (from is not null)
                q = q.Where(x =>
                    x.PayPaidAt >= from.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
                );
            if (to is not null)
                q = q.Where(x =>
                    x.PayPaidAt
                    < to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
                );
            if (buyerUid is not null)
                q = q.Where(x => x.PayBuyUid == buyerUid);
            return Results.Ok(
                await q.OrderByDescending(x => x.PayPaidAt)
                    .Take(300)
                    .Select(x => new
                    {
                        uid = x.PayUid,
                        paidAt = x.PayPaidAt,
                        amount = x.PayAmount,
                        method = x.PayPmt.PmtName,
                        methodCode = x.PayPmt.PmtCode,
                        reference = x.PayTransactionRef,
                        status = x.PayReceiptSdcU != null
                        && x.PayReceiptSdcU.StatusView!.DocStatus == "A"
                            ? "REVERSED"
                            : x.PayStatus,
                        buyer = x.PayBuyU != null ? x.PayBuyU.BuyFullName : null,
                        documentNo = x.PayReceiptSdcU != null
                            ? x.PayReceiptSdcU.StatusView!.DocumentNo
                            : null,
                        documentType = x.PayReceiptSdcU != null
                            ? x.PayReceiptSdcU.SdcDocType
                            : null,
                    })
                    .ToListAsync()
            );
        });
        p.MapPost(
                "/",
                async (
                    ReceiptRequest r,
                    ReceiptService svc,
                    HortoGestDbContext db,
                    SystemParameters par,
                    ClaimsPrincipal user
                ) =>
                {
                    var (uid, existed) = await svc.ReceiveAsync(
                        r with
                        {
                            Contingency = false,
                        },
                        Ctx(user)
                    );
                    var view = await Views.DocumentAsync(db, par, uid);
                    return existed
                        ? Results.Ok(view)
                        : Results.Created($"/api/v1/fss/documents/{uid}", view);
                }
            )
            .RequireAuthorization(Policies.FssSell);
        app.MapApiGroup("/fss/payment-methods", "FSS — Recebimentos")
            .RequireAuthorization(Policies.FssRead)
            .MapGet("/", async (HortoGestDbContext db) =>
                Results.Ok(
                    await db
                        .PaymentMethod.AsNoTracking()
                        .Where(m => m.PmtIsActive)
                        .Select(m => new
                        {
                            code = m.PmtCode,
                            name = m.PmtName,
                            requiresReference = m.PmtRequiresReference,
                            isCash = m.PmtIsCash,
                        })
                        .ToListAsync()
                )
            );
    }

    // ================================================================================= caixa (FSS-RF-010, FSSR-011)
    private static void MapCash(IEndpointRouteBuilder app)
    {
        var g = app.MapApiGroup("/fss/cash-sessions", "FSS — Caixa")
            .RequireAuthorization(Policies.FssRead);
        g.MapGet("/", async (HortoGestDbContext db, string? status) =>
            Results.Ok(
                await db
                    .CashSession.AsNoTracking()
                    .Where(c => !c.CssIsDeleted && (status == null || c.CssStatus == status))
                    .OrderByDescending(c => c.CssOpenedAt)
                    .Take(200)
                    .Select(c => new
                    {
                        uid = c.CssUid,
                        device = c.CssDev.DevName,
                        operatorName = c.CssOperatorUsr.UsrDisplayName,
                        openedAt = c.CssOpenedAt,
                        closedAt = c.CssClosedAt,
                        openingFloat = c.CssOpeningFloat,
                        expected = c.CssClosedAt == null
                            ? (decimal?)null
                            : c.CssOpeningFloat
                                + c.BalanceView!.CashReceived
                                + c.BalanceView.CashIn
                                - c.BalanceView.CashOut,
                        counted = c.CssCountedCash,
                        difference = c.CssClosedAt == null || c.CssCountedCash == null
                            ? (decimal?)null
                            : c.CssCountedCash
                                - (
                                    c.CssOpeningFloat
                                    + c.BalanceView!.CashReceived
                                    + c.BalanceView.CashIn
                                    - c.BalanceView.CashOut
                                ),
                        status = c.CssStatus,
                        remarks = c.CssRemarks,
                    })
                    .ToListAsync()
            )
        );
        g.MapGet("/{uid:guid}", async (Guid uid, CashSessionService svc) =>
            await svc.SummaryAsync(uid) is { } s
                ? Results.Ok(s)
                : Problems.NotFound("Sessão de caixa")
        );
        g.MapPost(
                "/{uid:guid}/verify",
                async (Guid uid, VerifyInput i, CashSessionService svc, ClaimsPrincipal user) =>
                {
                    await svc.VerifyAsync(uid, i.Remarks, user.UserId()!.Value);
                    return Results.NoContent();
                }
            )
            .RequireAuthorization(Policies.FssFinance);
    }

    // ================================================================================= séries, AGT e SAF-T (FSS-RF-011, 015)
    private static void MapFiscal(IEndpointRouteBuilder app)
    {
        var g = app.MapApiGroup("/fss/series", "FSS — Fiscal")
            .RequireAuthorization(Policies.FssFiscal);
        g.MapGet("/", async (HortoGestDbContext db) =>
            Results.Ok(
                await db
                    .InvoiceSeries.AsNoTracking()
                    .OrderByDescending(s => s.SerSeriesYear)
                    .ThenBy(s => s.SerCode)
                    .Select(s => new
                    {
                        id = s.SerId,
                        code = s.SerCode,
                        docType = s.SerDocType,
                        year = s.SerSeriesYear,
                        establishment = s.SerEstablishmentNo,
                        deviceId = s.SerDevId,
                        device = s.SerDev != null ? s.SerDev.DevName : null,
                        contingency = s.SerIsContingency,
                        firstNo = s.SerFirstNo,
                        lastNo = s.SerLastNo,
                        nextNo = (
                            db.DocumentCertification.Where(c => c.DceSerId == s.SerId)
                                .Max(c => (int?)c.DceNumber)
                            ?? s.SerFirstNo - 1
                        ) + 1,
                        status = s.SerStatus,
                        issued = db.DocumentCertification.Count(c => c.DceSerId == s.SerId),
                    })
                    .ToListAsync()
            )
        );
        g.MapPost("/", async (SeriesInput i, SeriesService svc) =>
        {
            if (i.DocType is not ("FT" or "FR" or "NC" or "ND" or "RC"))
                return Problems.Rule("FSS-RF-011", "Tipo de documento inválido.");
            var s = await svc.RequestAsync(i.DocType, i.Year, i.DeviceId, i.Contingency, default);
            return Results.Ok(
                new
                {
                    id = s.SerId,
                    code = s.SerCode,
                    status = s.SerStatus,
                }
            );
        });
        g.MapPost("/{id:int}/close", async (int id, SeriesService svc) =>
            await svc.CloseAsync(id) ? Results.NoContent() : Problems.NotFound("Série")
        );
        g.MapPost("/provision/{deviceId:guid}", async (Guid deviceId, SeriesService svc) =>
            Results.Ok(
                (
                    await svc.ProvisionDeviceAsync(
                        deviceId,
                        SalesDocumentService.LocalDate(DateTime.UtcNow).Year,
                        default
                    )
                ).Select(s => new
                {
                    id = s.SerId,
                    code = s.SerCode,
                    status = s.SerStatus,
                })
            )
        );

        var a = app.MapApiGroup("/fss/agt", "FSS — Fiscal")
            .RequireAuthorization(Policies.FssFiscal);
        a.MapGet("/", async (HortoGestDbContext db, IAgtClient agt) =>
            Results.Ok(
                new
                {
                    mode = agt.Mode,
                    documents = (
                        await db
                            .VwSalesDocumentStatus.AsNoTracking()
                            .Select(d => d.AgtStatus)
                            .ToListAsync()
                    )
                        .GroupBy(s => s)
                        .Select(gr => new { status = gr.Key, count = gr.Count() })
                        .ToList(),
                    pendingContingency = await db.VwSalesDocumentStatus.CountAsync(d =>
                        d.IsContingency == true && d.AgtStatus == "PENDING"
                    ),
                    submissions = await db
                        .AgtSubmission.AsNoTracking()
                        .OrderByDescending(s => s.AgsSubmittedAt)
                        .Take(30)
                        .Select(s => new
                        {
                            uid = s.AgsUid,
                            requestId = s.AgsRequestId,
                            submittedAt = s.AgsSubmittedAt,
                            count = s.AgsDocumentCount,
                            status = s.AgsValidationStatus,
                            http = s.AgsHttpStatus,
                        })
                        .ToListAsync(),
                    rejected = await db
                        .SalesDocument.AsNoTracking()
                        .Where(d => d.StatusView!.AgtStatus == "INVALID")
                        .OrderByDescending(d => d.SdcSystemEntryAt)
                        .Take(30)
                        .Select(d => new
                        {
                            uid = d.SdcUid,
                            documentNo = d.StatusView!.DocumentNo,
                            error = d
                                .AgtSubmissionDocument.OrderByDescending(x => x.AgdId)
                                .Select(x => x.AgdErrorCode + " " + x.AgdErrorDesc)
                                .FirstOrDefault(),
                        })
                        .ToListAsync(),
                }
            )
        );
        a.MapPost("/run", async (AgtService svc, CancellationToken ct) =>
            Results.Ok(await svc.RunAsync(ct))
        );

        app.MapApiGroup("/fss/saft", "FSS — Fiscal")
            .RequireAuthorization(Policies.FssFiscal)
            .MapGet(
                "/",
                async (
                    DateOnly from,
                    DateOnly to,
                    SaftExporter exp,
                    ClaimsPrincipal user,
                    CancellationToken ct
                ) =>
                {
                    var (bytes, name, _) = await exp.ExportAsync(from, to, user.UserId(), ct);
                    return Results.File(bytes, "application/xml", name);
                }
            );
    }

    // ================================================================================= relatórios e painel (FSS-RF-007)
    private static void MapReports(IEndpointRouteBuilder app)
    {
        var g = app.MapApiGroup("/fss/reports", "FSS — Relatórios")
            .RequireAuthorization(Policies.FssRead);
        g.MapGet("/summary", async (HortoGestDbContext db, SystemParameters par) =>
        {
            var today = SalesDocumentService.LocalDate(DateTime.UtcNow);
            var valid = db
                .SalesDocument.AsNoTracking()
                .Where(d =>
                    d.StatusView!.DocStatus == "N" && (d.SdcDocType == "FT" || d.SdcDocType == "FR")
                );
            var monthStart = new DateOnly(today.Year, today.Month, 1);
            return Results.Ok(
                new
                {
                    today = new
                    {
                        count = await valid.CountAsync(d => d.SdcDocumentDate == today),
                        total = await valid
                            .Where(d => d.SdcDocumentDate == today)
                            .SumAsync(d => (decimal?)d.SdcGrossTotal)
                            ?? 0,
                        cash = await valid
                            .Where(d => d.SdcDocumentDate == today && d.SdcPaymentTerms == "CASH")
                            .SumAsync(d => (decimal?)d.SdcGrossTotal)
                            ?? 0,
                        credit = await valid
                            .Where(d => d.SdcDocumentDate == today && d.SdcPaymentTerms == "CREDIT")
                            .SumAsync(d => (decimal?)d.SdcGrossTotal)
                            ?? 0,
                    },
                    month = new
                    {
                        total = await valid
                            .Where(d => d.SdcDocumentDate >= monthStart)
                            .SumAsync(d => (decimal?)d.SdcGrossTotal)
                            ?? 0,
                        received = await db
                            .Payment.Where(p =>
                                p.PayStatus != "REVERSED"
                                && p.PayPaidAt
                                    >= monthStart.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
                            )
                            .SumAsync(p => (decimal?)p.PayAmount)
                            ?? 0,
                    },
                    receivables = new
                    {
                        open = await db.VwOpenItems.SumAsync(o => o.OpenAmount) ?? 0,
                        overdue = await db
                            .VwOpenItems.Where(o => o.DaysOverdue > 0)
                            .SumAsync(o => o.OpenAmount)
                            ?? 0,
                        debtors = await db
                            .VwOpenItems.Select(o => o.BuyUid)
                            .Distinct()
                            .CountAsync(),
                    },
                    openLandings = await db.Landing.CountAsync(l =>
                        l.StatusView!.Status == "OPEN" && !l.LndIsDeleted
                    ),
                    unreconciled = await db.Landing.CountAsync(l =>
                        l.StatusView!.Status != "RECONCILED"
                        && !l.LndIsDeleted
                        && l.LndLandedAt < DateTime.UtcNow.AddDays(-3)
                    ),
                    agtPending = await db.VwSalesDocumentStatus.CountAsync(d =>
                        d.AgtStatus == "PENDING" || d.AgtStatus == "SENT"
                    ),
                    agtRejected = await db.VwSalesDocumentStatus.CountAsync(d =>
                        d.AgtStatus == "INVALID"
                    ),
                    openCashSessions = await db.CashSession.CountAsync(c => c.CssStatus == "OPEN"),
                    closedToVerify = await db.CashSession.CountAsync(c => c.CssStatus == "CLOSED"),
                }
            );
        });
        g.MapGet(
            "/sales",
            async (HortoGestDbContext db, DateOnly from, DateOnly to, string groupBy = "day") =>
            {
                var lines = db
                    .SalesDocumentLine.AsNoTracking()
                    .Where(l =>
                        l.SdlSdcU.StatusView!.DocStatus == "N"
                        && l.SdlSdcU.SdcDocumentDate >= from
                        && l.SdlSdcU.SdcDocumentDate <= to
                        && (
                            l.SdlSdcU.SdcDocType == "FT"
                            || l.SdlSdcU.SdcDocType == "FR"
                            || l.SdlSdcU.SdcDocType == "NC"
                        )
                    );
                var rows = await lines
                    .Select(l => new SalesRow(
                        l.SdlSdcU.SdcDocType == "NC" ? -1 : 1,
                        l.SdlSdcU.SdcDocumentDate,
                        l.SdlSdcU.SdcCustomerName,
                        l.SdlDescription,
                        l.SdlSdcU.SdcFisU != null ? l.SdlSdcU.SdcFisU.FisCode : "(sem pesca)",
                        l.SdlSdcU.SdcPaymentTerms,
                        l.SdlQuantity,
                        l.SdlLineNetAmount,
                        l.SdlTaxAmount
                    ))
                    .ToListAsync();
                Func<SalesRow, string> key = groupBy switch
                {
                    "buyer" => r => r.Buyer,
                    "product" => r => r.Product,
                    "fishing" => r => r.Fishing,
                    "terms" => r => r.Terms == "CREDIT" ? "Crédito" : "Pronto pagamento",
                    _ => r => r.Day.ToString("yyyy-MM-dd"),
                };
                return Results.Ok(
                    rows.GroupBy(key)
                        .Select(gr => new
                        {
                            key = gr.Key,
                            quantity = gr.Sum(r => r.Sign * r.Qty),
                            net = gr.Sum(r => r.Sign * r.Net),
                            tax = gr.Sum(r => r.Sign * r.Tax),
                            gross = gr.Sum(r => r.Sign * (r.Net + r.Tax)),
                        })
                        .OrderBy(r => groupBy == "day" ? r.key : "")
                        .ThenByDescending(r => r.gross)
                        .ToList()
                );
            }
        );
        g.MapGet("/aging", async (HortoGestDbContext db) =>
            Results.Ok(
                await db
                    .VwReceivablesAging.AsNoTracking()
                    .OrderByDescending(a => a.TotalOpen)
                    .ToListAsync()
            )
        );
        g.MapGet("/cash-journal", async (HortoGestDbContext db, DateOnly date) =>
        {
            var start = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddHours(-1);
            var end = start.AddDays(1);
            var pays = await db
                .Payment.AsNoTracking()
                .Where(p =>
                    p.PayPaidAt >= start
                    && p.PayPaidAt < end
                    && p.PayStatus != "REVERSED"
                    && (p.PayReceiptSdcU == null || p.PayReceiptSdcU.StatusView!.DocStatus == "N")
                )
                .Select(p => new
                {
                    at = p.PayPaidAt,
                    direction = "IN",
                    description = (
                        p.PayReceiptSdcU != null
                            ? p.PayReceiptSdcU.StatusView!.DocumentNo + " — "
                            : ""
                    ) + (p.PayBuyU != null ? p.PayBuyU.BuyFullName : "Consumidor final"),
                    method = p.PayPmt.PmtName,
                    isCash = p.PayPmt.PmtIsCash,
                    amount = p.PayAmount,
                })
                .ToListAsync();
            var moves = await db
                .CashMovement.AsNoTracking()
                .Where(m => m.CsmOccurredAt >= start && m.CsmOccurredAt < end && !m.CsmIsDeleted)
                .Select(m => new
                {
                    at = m.CsmOccurredAt,
                    direction = m.CsmDirection,
                    description = m.CsmReason,
                    method = "Numerário",
                    isCash = true,
                    amount = m.CsmAmount,
                })
                .ToListAsync();
            var all = pays.Concat(moves).OrderBy(x => x.at).ToList();
            return Results.Ok(
                new
                {
                    date,
                    entries = all,
                    totals = all.GroupBy(x => x.method)
                        .Select(gr => new
                        {
                            method = gr.Key,
                            inflow = gr.Where(x => x.direction == "IN").Sum(x => x.amount),
                            outflow = gr.Where(x => x.direction == "OUT").Sum(x => x.amount),
                        }),
                }
            );
        });
        g.MapGet("/balance", async (HortoGestDbContext db, DateOnly from, DateOnly to) =>
        {
            var docs = db
                .SalesDocument.AsNoTracking()
                .Where(d =>
                    d.StatusView!.DocStatus == "N"
                    && d.SdcDocumentDate >= from
                    && d.SdcDocumentDate <= to
                );
            decimal Sum(IQueryable<SalesDocument> q) => q.Sum(d => (decimal?)d.SdcGrossTotal) ?? 0;
            var start = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            return Results.Ok(
                new
                {
                    from,
                    to,
                    cashSales = Sum(docs.Where(d => d.SdcDocType == "FR")),
                    creditSales = Sum(docs.Where(d => d.SdcDocType == "FT")),
                    creditNotes = Sum(docs.Where(d => d.SdcDocType == "NC")),
                    receipts = Sum(docs.Where(d => d.SdcDocType == "RC")),
                    cashOut = await db
                        .CashMovement.Where(m =>
                            m.CsmDirection == "OUT"
                            && m.CsmOccurredAt >= start
                            && m.CsmOccurredAt < end
                            && !m.CsmIsDeleted
                        )
                        .SumAsync(m => (decimal?)m.CsmAmount)
                        ?? 0,
                    receivablesAtEnd = await db.VwOpenItems.SumAsync(o => o.OpenAmount) ?? 0,
                    // caixas vendidas dos lotes no período (linhas FR/FT − NC em vigor; peso convertido pelo peso nominal da caixa)
                    boxesSold = await db
                        .SalesDocumentLine.Where(l =>
                            l.SdlSdcU.SdcLndUid != null
                            && l.SdlSdcU.StatusView!.DocStatus == "N"
                            && l.SdlSdcU.SdcSystemEntryAt >= start
                            && l.SdlSdcU.SdcSystemEntryAt < end
                            && (
                                l.SdlSdcU.SdcDocType == "FR"
                                || l.SdlSdcU.SdcDocType == "FT"
                                || l.SdlSdcU.SdcDocType == "NC"
                            )
                        )
                        .SumAsync(l =>
                            (decimal?)(
                                (l.SdlSdcU.SdcDocType == "NC" ? -1 : 1)
                                * (
                                    l.SdlPrd.PrdUomCode == "BX"
                                    || l.SdlPrd.PrdUomCode == "H87"
                                    || l.SdlPrd.PrdNominalWeightKg == null
                                    || l.SdlPrd.PrdNominalWeightKg <= 0
                                        ? l.SdlQuantity
                                        : l.SdlQuantity / l.SdlPrd.PrdNominalWeightKg.Value
                                )
                            )
                        )
                        ?? 0,
                }
            );
        });
    }
}
