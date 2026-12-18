/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Globalization;
using System.Security.Claims;
using System.Text;
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Modules.Ems.Contracts;
using HortoGest.Modules.Ems.Services;
using HortoGest.Platform.Http;
using HortoGest.Platform.Http.Contracts;
using HortoGest.Platform.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using static HortoGest.Modules.Ems.Services.ExpenseService;

namespace HortoGest.Modules.Ems.Endpoints;

/// <summary>Endpoints do EMS: despesas, fornecedores, configuração, recorrentes, remunerações, adiantamentos, resultados e relatórios.</summary>
public static class EmsEndpoints
{
    private static IReadOnlySet<string> RolesOf(ClaimsPrincipal u) =>
        u.FindAll(ClaimTypes.Role).Select(c => c.Value).ToHashSet();

    public static void MapEmsEndpoints(this IEndpointRouteBuilder app)
    {
        MapExpenses(app);
        MapSuppliers(app);
        MapConfig(app);
        MapPayroll(app);
        MapResults(app);
        MapReports(app);
    }

    // ================================================================================= despesas
    private static void MapExpenses(IEndpointRouteBuilder app)
    {
        var g = app.MapApiGroup("/ems/expenses", "EMS — Despesas");
        g.MapGet(
                "/",
                async (
                    HortoGestDbContext db,
                    ExpenseService svc,
                    ApprovalService approvals,
                    ClaimsPrincipal user,
                    string? status,
                    int? categoryId,
                    int? vesselId,
                    int? costCenterId,
                    Guid? fishingUid,
                    DateOnly? from,
                    DateOnly? to,
                    string? q,
                    bool? mine,
                    bool? toApprove,
                    int page = 1,
                    int size = 50
                ) =>
                {
                    var me = user.UserId();
                    var roles = RolesOf(user);
                    var canReadAll = roles.Overlaps([
                        Roles.Admin,
                        Roles.Management,
                        Roles.Finance,
                        Roles.Accountant,
                        Roles.FleetManager,
                    ]);

                    var query = db.Expense.AsNoTracking().Where(e => !e.ExpIsDeleted);
                    if (!canReadAll || mine == true)
                        query = query.Where(e => e.ExpCreatedBy == me || e.ExpSubmittedBy == me);

                    if (!string.IsNullOrWhiteSpace(status))
                    {
                        var st = status.Split(',');
                        query = query.Where(e => st.Contains(e.StatusView!.Status));
                    }
                    if (categoryId is not null)
                        query = query.Where(e => e.ExpExcId == categoryId);

                    if (vesselId is not null)
                        query = query.Where(e => e.ExpVslId == vesselId);

                    if (costCenterId is not null)
                        query = query.Where(e => e.ExpCctId == costCenterId);

                    if (fishingUid is not null)
                        query = query.Where(e => e.ExpFisUid == fishingUid);

                    if (from is not null)
                        query = query.Where(e => e.ExpExpenseDate >= from);

                    if (to is not null)
                        query = query.Where(e => e.ExpExpenseDate <= to);

                    if (!string.IsNullOrWhiteSpace(q))
                        query = query.Where(e =>
                            e.ExpDescription.ToLower().Contains(q!.ToLower())
                            || e.ExpCode.ToLower().Contains(q!.ToLower())
                            || (e.ExpSupplierDocNo ?? "").ToLower().Contains(q!.ToLower())
                            || (
                                e.ExpCsu != null
                                && e.ExpCsu.CsuCpy.CpyName.ToLower().Contains(q!.ToLower())
                            )
                        );

                    if (toApprove == true)
                    {
                        // despesas cujo próximo nível é aprovado por um dos papéis do utilizador (e que não submeteu)
                        var submitted = await query
                            .Include(e => e.StatusView)
                            .Where(e =>
                                e.StatusView!.Status == "SUBMITTED"
                                && e.ExpSubmittedBy != me
                                && !e.ExpenseApproval.Any(a =>
                                    a.EapRound == e.ExpSubmissionRound && a.EapUsrId == me
                                )
                            )
                            .ToListAsync();
                        var mineUids = new List<Guid>();

                        foreach (var e in submitted)
                            if (
                                (await approvals.RequiredAsync(e, default)).ElementAtOrDefault(
                                    e.StatusView!.ApprovalLevelDone
                                )
                                    is { Role: { } r }
                                && roles.Contains(r)
                            )
                                mineUids.Add(e.ExpUid);

                        query = query.Where(e => mineUids.Contains(e.ExpUid));

                    }

                    size = Math.Clamp(size, 1, 200);
                    var total = await query.CountAsync();
                    var items = await query
                        .OrderByDescending(e => e.ExpExpenseDate)
                        .ThenByDescending(e => e.ExpCode)
                        .Skip((Math.Max(page, 1) - 1) * size)
                        .Take(size)
                        .Select(e => new
                        {
                            uid = e.ExpUid,
                            code = e.ExpCode,
                            status = e.StatusView!.Status,
                            date = e.ExpExpenseDate,
                            description = e.ExpDescription,
                            category = e.ExpExc.ExcName,
                            costCenter = e.ExpCct.CctName,
                            vessel = e.ExpVsl != null ? e.ExpVsl.VslName : null,
                            fishingCode = e.ExpFisU != null ? e.ExpFisU.FisCode : null,
                            supplier = e.ExpCsu != null ? e.ExpCsu.CsuCpy.CpyName : null,
                            grossAmount = e.ExpGrossAmount,
                            currency = e.ExpCurCode,
                            amountAoa = e.ExpAmountAoa,
                            dueDate = e.ExpDueDate,
                            origin = e.ExpOrigin,
                            hasReceipt = e.ExpReceiptAttUid != null,
                            paid = e.ExpensePayment.Where(p => !p.EpyIsDeleted)
                                .Sum(p => (decimal?)p.EpyAmount)
                                ?? 0,
                            levelDone = e.StatusView!.ApprovalLevelDone,
                            costClass = e.ExpCostClass,
                        })
                        .ToListAsync();

                    return Results.Ok(new Page<object>(items, total));
                }
            )
            .RequireAuthorization(p =>
                p.RequireRole(
                    Roles.Admin,
                    Roles.Management,
                    Roles.Finance,
                    Roles.Accountant,
                    Roles.FleetManager,
                    Roles.Master,
                    Roles.SalesOperator
                )
            );

        g.MapGet(
            "/{uid:guid}",
            async (Guid uid, HortoGestDbContext db, ApprovalService svc, ClaimsPrincipal user) =>
                await EmsViews.ExpenseAsync(db, svc, uid, user.UserId(), RolesOf(user)) is { } v
                    ? Results.Ok(v)
                    : Problems.NotFound("Despesa")
        );

        var w = g.MapGroup("").RequireAuthorization(Policies.EmsRegister);
        w.MapPost(
            "/",
            async (
                ExpenseInput i,
                ExpenseService svc,
                HortoGestDbContext db,
                ClaimsPrincipal user
            ) =>
            {
                var uid = await svc.CreateAsync(i, user.UserId());
                return Results.Created(
                    $"/api/v1/ems/expenses/{uid}",
                    new
                    {
                        uid,
                        code = await db
                            .Expense.Where(e => e.ExpUid == uid)
                            .Select(e => e.ExpCode)
                            .FirstAsync(),
                    }
                );
            }
        );

        w.MapPut(
            "/{uid:guid}",
            async (
                Guid uid,
                ExpenseInput i,
                HttpRequest req,
                ExpenseService svc,
                HortoGestDbContext db,
                ClaimsPrincipal user
            ) =>
            {
                await svc.UpdateAsync(uid, i, req.IfMatch(), user.UserId(), RolesOf(user));
                return Results.NoContent();
            }
        );

        w.MapPost(
            "/{uid:guid}/submit",
            async (Guid uid, ExpenseService svc, ClaimsPrincipal user) =>
            {
                await svc.SubmitAsync(uid, user.UserId()!.Value);
                return Results.NoContent();
            }
        );

        w.MapPost(
            "/{uid:guid}/reopen",
            async (Guid uid, ExpenseService svc, ClaimsPrincipal user) =>
            {
                await svc.ReopenAsync(uid, user.UserId()!.Value, RolesOf(user));
                return Results.NoContent();
            }
        );

        g.MapPost(
            "/{uid:guid}/approve",
            async (Guid uid, DecisionInput i, ApprovalService svc, ClaimsPrincipal user) =>
            {
                await svc.DecideAsync(uid, true, i.Comment, user.UserId()!.Value, RolesOf(user));
                return Results.NoContent();
            }
        );

        g.MapPost(
            "/{uid:guid}/reject",
            async (Guid uid, DecisionInput i, ApprovalService svc, ClaimsPrincipal user) =>
            {
                await svc.DecideAsync(uid, false, i.Comment, user.UserId()!.Value, RolesOf(user));
                return Results.NoContent();
            }
        );

        g.MapPost(
            "/{uid:guid}/cancel",
            async (
                Guid uid,
                CancelInput i,
                ExpenseService svc,
                HortoGestDbContext db,
                ClaimsPrincipal user
            ) =>
            {
                await svc.CancelAsync(uid, i.Reason, user.UserId(), RolesOf(user));
                return Results.NoContent();
            }
        );

        g.MapPost(
                "/{uid:guid}/payments",
                async (Guid uid, PaymentInput i, ExpensePaymentService svc, ClaimsPrincipal user) =>
                    Results.Created(
                        $"/api/v1/ems/expenses/{uid}",
                        new { uid = await svc.PayAsync(uid, i, user.UserId()!.Value) }
                    )
            )
            .RequireAuthorization(Policies.EmsFinance);

        g.MapPost(
                "/{uid:guid}/agt-validation",
                async (Guid uid, AgtValidationInput i, SupplierInvoiceCheckService svc) =>
                {
                    await svc.ValidateAsync(uid, i);
                    return Results.NoContent();
                }
            )
            .RequireAuthorization(Policies.EmsFinance);

        var l = app.MapApiGroup("/ems/lookups", "EMS — Despesas");
        l.MapGet("/", async (HortoGestDbContext db, SystemParameters par) =>
        {
            var taxId = await par.TextAsync("FSS_TAXPAYER_TAX_ID", "", default);
            return Results.Ok(
                new
                {
                    categories = await db
                        .ExpenseCategory.AsNoTracking()
                        .Where(c => c.ExcIsActive)
                        .OrderBy(c => c.ExcName)
                        .Select(c => new
                        {
                            id = c.ExcId,
                            code = c.ExcCode,
                            name = c.ExcName,
                            requiresVessel = c.ExcRequiresVessel,
                            requiresFishing = c.ExcRequiresFishing,
                            requiresReceipt = c.ExcRequiresReceipt,
                            costClass = c.ExcDefaultCostClass,
                            pgcAccount = c.ExcPgcAccount,
                        })
                        .ToListAsync(),
                    costCenters = await db
                        .CostCenter.AsNoTracking()
                        .Where(c => c.CctIsActive)
                        .OrderBy(c => c.CctCode)
                        .Select(c => new
                        {
                            id = c.CctId,
                            code = c.CctCode,
                            name = c.CctName,
                            vesselId = c.CctVslId,
                        })
                        .ToListAsync(),
                    suppliers = await db
                        .CompanySupplier.AsNoTracking()
                        .Where(s => s.CsuIsActive)
                        .OrderBy(s => s.CsuCpy.CpyName)
                        .Select(s => new
                        {
                            id = s.CsuId,
                            name = s.CsuCpy.CpyName,
                            taxId = s.CsuCpy.CpyTaxId,
                            defaultCategoryId = s.CsuDefaultExcId,
                            paymentTermDays = s.CsuPaymentTermDays,
                        })
                        .ToListAsync(),
                    paymentMethods = await db
                        .PaymentMethod.AsNoTracking()
                        .Where(m => m.PmtIsActive)
                        .Select(m => new
                        {
                            code = m.PmtCode,
                            name = m.PmtName,
                            requiresReference = m.PmtRequiresReference,
                        })
                        .ToListAsync(),
                    bankAccounts = await db
                        .BankAccount.AsNoTracking()
                        .Where(b => b.BkaIsActive && b.BkaCpy != null && b.BkaCpy.CpyTaxId == taxId)
                        .Select(b => new
                        {
                            id = b.BkaId,
                            iban = b.BkaIban,
                            bank = b.BkaBnk.BnkName,
                        })
                        .ToListAsync(),
                    currencies = await db
                        .Currency.AsNoTracking()
                        .Select(c => c.CurCode)
                        .ToListAsync(),
                    receiptMaxKb = await par.IntAsync("EMS_RECEIPT_MAX_KB", 300),
                }
            );
        });

        l.MapGet("/exchange-rate", async (string currency, DateOnly date, ExpenseService svc) =>
            await svc.RateAsync(currency.ToUpperInvariant(), date, default) is { } r
                ? Results.Ok(
                    new
                    {
                        currency,
                        date,
                        rate = r,
                    }
                )
                : Problems.NotFound($"Taxa BNA {currency}/AOA até {date:dd/MM/yyyy}")
        );

    }

    // ================================================================================= fornecedores (EMS-RF-004)
    private static void MapSuppliers(IEndpointRouteBuilder app)
    {
        var g = app.MapApiGroup("/ems/suppliers", "EMS — Fornecedores")
            .RequireAuthorization(Policies.EmsRead);
        g.MapGet("/", async (HortoGestDbContext db, string? q) =>
            Results.Ok(
                await db
                    .CompanySupplier.AsNoTracking()
                    .Where(s =>
                        string.IsNullOrEmpty(q)
                        || s.CsuCpy.CpyName.ToLower().Contains(q!.ToLower())
                        || s.CsuCpy.CpyTaxId == q
                    )
                    .OrderBy(s => s.CsuCpy.CpyName)
                    .Select(s => new
                    {
                        id = s.CsuId,
                        companyId = s.CsuCpyId,
                        name = s.CsuCpy.CpyName,
                        legalName = s.CsuCpy.CpyLegalName,
                        taxId = s.CsuCpy.CpyTaxId,
                        partyType = s.CsuCpy.CpyPartyType,
                        phone = s.CsuCpy.CpyPhone,
                        email = s.CsuCpy.CpyEmail,
                        address = s.CsuCpy.CpyAddressLine,
                        city = s.CsuCpy.CpyCity,
                        defaultCategoryId = s.CsuDefaultExcId,
                        defaultCategory = s.CsuDefaultExc != null ? s.CsuDefaultExc.ExcName : null,
                        paymentTermDays = s.CsuPaymentTermDays,
                        bankAccountId = s.CsuDefaultBkaId,
                        iban = s.CsuDefaultBka != null ? s.CsuDefaultBka.BkaIban : null,
                        bankId = s.CsuDefaultBka != null ? (int?)s.CsuDefaultBka.BkaBnkId : null,
                        isActive = s.CsuIsActive,
                        rowVersion = s.CsuRowVersion,
                        open = db.VwExpenseCost.Where(c =>
                                c.ExpCsuId == s.CsuId && c.ExpStatus == "APPROVED"
                            )
                            .Sum(c => (decimal?)(c.ExpGrossAmount - c.PaidAmount))
                            ?? 0,
                        total12m = db.VwExpenseCost.Where(c =>
                                c.ExpCsuId == s.CsuId
                                && (c.ExpStatus == "APPROVED" || c.ExpStatus == "PAID")
                                && c.ExpExpenseDate
                                    >= DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-1))
                            )
                            .Sum(c => c.ExpAmountAoa)
                            ?? 0,
                    })
                    .ToListAsync()
            )
        );

        var w = g.MapGroup("").RequireAuthorization(Policies.EmsFinance);
        w.MapPost("/", async (SupplierInput i, SupplierService svc) =>
        {
            var id = await svc.CreateAsync(i);
            return Results.Created($"/api/v1/ems/suppliers/{id}", new { id });
        });

        w.MapPut("/{id:int}", async (int id, SupplierInput i, SupplierService svc) =>
            await svc.UpdateAsync(id, i) ? Results.NoContent() : Problems.NotFound("Fornecedor")
        );

    }

    // ================================================================================= configuração (EMS-RF-005, 006)
    private static void MapConfig(IEndpointRouteBuilder app)
    {
        var g = app.MapApiGroup("/ems/config", "EMS — Configuração")
            .RequireAuthorization(Policies.EmsRead);
        var w = g.MapGroup("").RequireAuthorization(Policies.EmsConfig);
        g.MapGet("/categories", async (HortoGestDbContext db) =>
            Results.Ok(
                await db
                    .ExpenseCategory.AsNoTracking()
                    .OrderBy(c => c.ExcName)
                    .Select(c => new
                    {
                        id = c.ExcId,
                        code = c.ExcCode,
                        name = c.ExcName,
                        parentId = c.ExcParentExcId,
                        pgcAccount = c.ExcPgcAccount,
                        defaultCostClass = c.ExcDefaultCostClass,
                        requiresVessel = c.ExcRequiresVessel,
                        requiresFishing = c.ExcRequiresFishing,
                        requiresReceipt = c.ExcRequiresReceipt,
                        isCommonTripCost = c.ExcIsCommonTripCost,
                        isActive = c.ExcIsActive,
                    })
                    .ToListAsync()
            )
        );

        w.MapPost(
            "/categories",
            async (CategoryInput i, HortoGestDbContext db, ExpenseCategoryService svc) =>
            {
                var c = new ExpenseCategory();
                Apply(c, i);
                db.ExpenseCategory.Add(c);
                await svc.CommitAsync();
                return Results.Created("", new { id = c.ExcId });
            }
        );

        w.MapPut(
            "/categories/{id:int}",
            async (int id, CategoryInput i, HortoGestDbContext db, ExpenseCategoryService svc) =>
            {
                var c = await db.ExpenseCategory.FindAsync(id);
                if (c is null)
                    return Problems.NotFound("Categoria");
                Apply(c, i);
                await svc.CommitAsync();
                return Results.NoContent();
            }
        );

        g.MapGet("/cost-centers", async (HortoGestDbContext db) =>
            Results.Ok(
                await db
                    .CostCenter.AsNoTracking()
                    .OrderBy(c => c.CctCode)
                    .Select(c => new
                    {
                        id = c.CctId,
                        code = c.CctCode,
                        name = c.CctName,
                        centerType = c.CctCenterType,
                        vesselId = c.CctVslId,
                        vessel = c.CctVsl != null ? c.CctVsl.VslName : null,
                        isActive = c.CctIsActive,
                    })
                    .ToListAsync()
            )
        );

        w.MapPost(
            "/cost-centers",
            async (CostCenterInput i, HortoGestDbContext db, CostCenterService svc) =>
            {
                // centro de embarcação sem embarcação: regra da gravação (CostCenterRules, EMS-RF-005)
                var c = new CostCenter
                {
                    CctCode = i.Code,
                    CctName = i.Name,
                    CctCenterType = i.CenterType,
                    CctVslId = i.VesselId,
                    CctIsActive = i.IsActive,
                };
                db.CostCenter.Add(c);
                await svc.CommitAsync();
                return Results.Created("", new { id = c.CctId });
            }
        );

        w.MapPut(
            "/cost-centers/{id:int}",
            async (int id, CostCenterInput i, HortoGestDbContext db, CostCenterService svc) =>
            {
                var c = await db.CostCenter.FindAsync(id);
                if (c is null)
                    return Problems.NotFound("Centro de custo");
                c.CctCode = i.Code;
                c.CctName = i.Name;
                c.CctCenterType = i.CenterType;
                c.CctVslId = i.VesselId;
                c.CctIsActive = i.IsActive;
                await svc.CommitAsync();
                return Results.NoContent();
            }
        );

        g.MapGet("/approval-rules", async (HortoGestDbContext db) =>
            Results.Ok(
                await db
                    .ApprovalRule.AsNoTracking()
                    .OrderBy(r => r.AprApprovalLevel)
                    .ThenBy(r => r.AprMinAmountAoa)
                    .Select(r => new
                    {
                        id = r.AprId,
                        categoryId = r.AprExcId,
                        category = r.AprExc != null ? r.AprExc.ExcName : null,
                        minAmountAoa = r.AprMinAmountAoa,
                        maxAmountAoa = r.AprMaxAmountAoa,
                        approverRole = r.AprApproverRole,
                        approvalLevel = r.AprApprovalLevel,
                        isActive = r.AprIsActive,
                    })
                    .ToListAsync()
            )
        );

        w.MapPost(
            "/approval-rules",
            async (ApprovalRuleInput i, HortoGestDbContext db, ApprovalRuleService svc) =>
            {
                var r = new ApprovalRule();
                Apply(r, i);
                db.ApprovalRule.Add(r);
                await svc.CommitAsync();
                return Results.Created("", new { id = r.AprId });
            }
        );

        w.MapPut(
            "/approval-rules/{id:int}",
            async (int id, ApprovalRuleInput i, HortoGestDbContext db, ApprovalRuleService svc) =>
            {
                var r = await db.ApprovalRule.FindAsync(id);
                if (r is null)
                    return Problems.NotFound("Regra");
                Apply(r, i);
                await svc.CommitAsync();
                return Results.NoContent();
            }
        );

        g.MapGet("/irt", async (HortoGestDbContext db) =>
            Results.Ok(
                await db
                    .IrtBracket.AsNoTracking()
                    .OrderByDescending(b => b.ItbValidFrom)
                    .ThenBy(b => b.ItbLowerAoa)
                    .Select(b => new
                    {
                        validFrom = b.ItbValidFrom,
                        lowerAoa = b.ItbLowerAoa,
                        upperAoa = b.ItbUpperAoa,
                        fixedAoa = b.ItbFixedAoa,
                        ratePct = b.ItbRatePct,
                        excessOverAoa = b.ItbExcessOverAoa,
                    })
                    .ToListAsync()
            )
        );

        w.MapPut("/irt", async (IrtTableInput i, IrtTableService svc) =>
        {
            // continuidade e taxas da tabela: regra da gravação (IrtBracketRules, EMS-RF-007); a tabela anterior só sai se a nova for válida
            await svc.ReplaceAsync(
                i.ValidFrom,
                i.Brackets.OrderBy(x => x.LowerAoa)
                    .Select(x => new IrtBracket
                    {
                        ItbLowerAoa = x.LowerAoa,
                        ItbUpperAoa = x.UpperAoa,
                        ItbFixedAoa = x.FixedAoa,
                        ItbRatePct = x.RatePct,
                        ItbExcessOverAoa = x.ExcessOverAoa,
                    })
            );
            return Results.NoContent();
        });

        // despesas recorrentes (EMS-RF-006)
        var r = app.MapApiGroup("/ems/recurring", "EMS — Despesas recorrentes")
            .RequireAuthorization(Policies.EmsRead);
        r.MapGet("/", async (HortoGestDbContext db) =>
            Results.Ok(
                await db
                    .RecurringExpense.AsNoTracking()
                    .OrderBy(x => x.RexNextDueDate)
                    .Select(x => new
                    {
                        id = x.RexId,
                        name = x.RexName,
                        categoryId = x.RexExcId,
                        category = x.RexExc.ExcName,
                        costCenterId = x.RexCctId,
                        costCenter = x.RexCct.CctName,
                        supplierId = x.RexCsuId,
                        supplier = x.RexCsu != null ? x.RexCsu.CsuCpy.CpyName : null,
                        amount = x.RexAmount,
                        currency = x.RexCurCode,
                        frequency = x.RexFrequency,
                        nextDueDate = x.RexNextDueDate,
                        vesselId = x.RexVslId,
                        description = x.RexDescription,
                        endDate = x.RexEndDate,
                        isActive = x.RexIsActive,
                        generated = x.Expense.Count,
                    })
                    .ToListAsync()
            )
        );

        var rw = r.MapGroup("").RequireAuthorization(Policies.EmsFinance);
        rw.MapPost(
            "/",
            async (RecurringInput i, HortoGestDbContext db, RecurringExpenseService svc) =>
            {
                var x = new RecurringExpense();
                Apply(x, i);
                db.RecurringExpense.Add(x);
                await svc.CommitAsync();
                return Results.Created("", new { id = x.RexId });
            }
        );

        rw.MapPut(
            "/{id:int}",
            async (int id, RecurringInput i, HortoGestDbContext db, RecurringExpenseService svc) =>
            {
                var x = await db.RecurringExpense.FindAsync(id);
                if (x is null)
                    return Problems.NotFound("Despesa recorrente");
                Apply(x, i);
                await svc.CommitAsync();
                return Results.NoContent();
            }
        );

        rw.MapPost("/run", async (ExpenseAutomation auto, RecurringExpenseService recurring) =>
            Results.Ok(
                new
                {
                    generated = await recurring.GenerateDueAsync(Today()),
                    suggested = await auto.SweepAsync(),
                }
            )
        );

    }

    private static void Apply(ExpenseCategory c, CategoryInput i)
    {
        c.ExcCode = i.Code.Trim().ToUpperInvariant();
        c.ExcName = i.Name.Trim();
        c.ExcParentExcId = i.ParentId;
        c.ExcPgcAccount = NullIfBlank(i.PgcAccount);
        c.ExcDefaultCostClass = i.DefaultCostClass is "CAPEX" ? "CAPEX" : "OPEX";
        c.ExcRequiresVessel = i.RequiresVessel;
        c.ExcRequiresFishing = i.RequiresFishing;
        c.ExcRequiresReceipt = i.RequiresReceipt;
        c.ExcIsCommonTripCost = i.IsCommonTripCost;
        c.ExcIsActive = i.IsActive;
    }

    private static void Apply(ApprovalRule r, ApprovalRuleInput i)
    {
        r.AprExcId = i.CategoryId;
        r.AprMinAmountAoa = i.MinAmountAoa;
        r.AprMaxAmountAoa = i.MaxAmountAoa;
        r.AprApproverRole = i.ApproverRole;
        r.AprApprovalLevel = i.ApprovalLevel;
        r.AprIsActive = i.IsActive;
    }

    private static void Apply(RecurringExpense x, RecurringInput i)
    {
        x.RexName = i.Name.Trim();
        x.RexExcId = i.CategoryId;
        x.RexCctId = i.CostCenterId;
        x.RexCsuId = i.SupplierId;
        x.RexAmount = i.Amount;
        x.RexCurCode = i.Currency ?? "AOA";
        x.RexFrequency = i.Frequency;
        x.RexNextDueDate = i.NextDueDate;
        x.RexVslId = i.VesselId;
        x.RexDescription = NullIfBlank(i.Description);
        x.RexEndDate = i.EndDate;
        x.RexIsActive = i.IsActive;
    }

    // ================================================================================= remunerações e adiantamentos (EMS-RF-007, 008)
    private static void MapPayroll(IEndpointRouteBuilder app)
    {
        var g = app.MapApiGroup("/ems/payroll-runs", "EMS — Remunerações")
            .RequireAuthorization(Policies.EmsRead);
        g.MapGet("/", async (HortoGestDbContext db) =>
            Results.Ok(
                await db
                    .PayrollRun.AsNoTracking()
                    .OrderByDescending(r => r.PyrPeriodEnd)
                    .ThenByDescending(r => r.PyrId)
                    .Take(100)
                    .Select(r => new
                    {
                        id = r.PyrId,
                        runType = r.PyrRunType,
                        periodStart = r.PyrPeriodStart,
                        periodEnd = r.PyrPeriodEnd,
                        fishingUid = r.PyrFisUid,
                        fishingCode = r.PyrFisU != null ? r.PyrFisU.FisCode : null,
                        status = r.PyrStatus,
                        totalGross = r.PyrTotalGross,
                        totalNet = r.PyrTotalNet,
                        employerInss = r.PyrTotalEmployerInss,
                        pool = r.PyrSharePoolAmount,
                        employees = r.PayrollItem.Count,
                    })
                    .ToListAsync()
            )
        );

        g.MapGet("/{id:int}", async (int id, HortoGestDbContext db) =>
        {
            var r = await db
                .PayrollRun.AsNoTracking()
                .Where(x => x.PyrId == id)
                .Select(x => new
                {
                    id = x.PyrId,
                    runType = x.PyrRunType,
                    periodStart = x.PyrPeriodStart,
                    periodEnd = x.PyrPeriodEnd,
                    fishingUid = x.PyrFisUid,
                    fishingCode = x.PyrFisU != null ? x.PyrFisU.FisCode : null,
                    vessel = x.PyrFisU != null ? x.PyrFisU.FisVsl.VslName : null,
                    status = x.PyrStatus,
                    totalGross = x.PyrTotalGross,
                    totalNet = x.PyrTotalNet,
                    employerInss = x.PyrTotalEmployerInss,
                    pool = x.PyrSharePoolAmount,
                    netRevenue = x.PyrNetRevenueAoa,
                    commonCosts = x.PyrCommonCostsAoa,
                    crewPercent = x.PyrCrewPercent,
                    createdBy = x.PyrCreatedBy,
                    approvedBy = x.PyrApprovedByNavigation != null
                        ? x.PyrApprovedByNavigation.UsrDisplayName
                        : null,
                    approvedAt = x.PyrApprovedAt,
                    items = x
                        .PayrollItem.OrderBy(i => i.PyiEmp.EmpNumber)
                        .Select(i => new
                        {
                            id = i.PyiId,
                            employeeId = i.PyiEmpId,
                            number = i.PyiEmp.EmpNumber,
                            name = i.PyiEmp.EmpFullName,
                            category = i.PyiEmp.EmpEjc.EjcName,
                            basis = i.PyiBasis,
                            gross = i.PyiGrossAmount,
                            inssEmployee = i.PyiInssEmployee,
                            inssEmployer = i.PyiInssEmployer,
                            taxable = i.PyiTaxableAmount,
                            irt = i.PyiIrtAmount,
                            advances = i.PayrollAdvanceDeduction.Sum(d => (decimal?)d.PadAmount)
                                ?? 0,
                            net = i.PyiNetAmount,
                            expenseUid = i.PyiExpUid,
                            expenseStatus = i.PyiExpU != null ? i.PyiExpU.StatusView!.Status : null,
                        })
                        .ToList(),
                })
                .FirstOrDefaultAsync();
            return r is null ? Problems.NotFound("Processamento") : Results.Ok(r);
        });

        var f = g.MapGroup("").RequireAuthorization(Policies.EmsFinance);
        f.MapPost("/monthly", async (MonthlyRunInput i, PayrollService svc) =>
            Results.Created("", new { id = await svc.CreateMonthlyAsync(i) })
        );

        f.MapPost("/catch-share", async (CatchShareRunInput i, PayrollService svc) =>
        {
            var (id, w) = await svc.CreateCatchShareAsync(i);
            return Results.Created("", new { id, warnings = w });
        });

        f.MapPost("/{id:int}/recalculate", async (int id, PayrollService svc) =>
            Results.Ok(new { warnings = await svc.RecalculateAsync(id) })
        );

        f.MapPost(
            "/{id:int}/pay",
            async (int id, PayRunInput i, PayrollService svc, ClaimsPrincipal user) =>
                Results.Ok(new { paid = await svc.PayAllAsync(id, i, user.UserId()!.Value) })
        );

        f.MapPost("/{id:int}/cancel", async (int id, PayrollService svc) =>
        {
            await svc.CancelAsync(id);
            return Results.NoContent();
        });

        g.MapPost("/{id:int}/approve", async (int id, PayrollService svc, ClaimsPrincipal user) =>
            {
                await svc.ApproveAsync(id, user.UserId()!.Value);
                return Results.NoContent();
            })
            .RequireAuthorization(Policies.EmsManagement);

        g.MapGet("/catch-share-candidates", async (HortoGestDbContext db, PayrollService svc) =>
        {
            var list = await db
                .Fishing.AsNoTracking()
                .Where(x =>
                    x.StatusView!.Status == "COMPLETED"
                    && !db.PayrollRun.Any(r =>
                        r.PyrFisUid == x.FisUid && r.PyrStatus != "CANCELLED"
                    )
                )
                .OrderByDescending(x => x.FishingCompletion!.FcmActualReturnAt)
                .Take(20)
                .Select(x => new
                {
                    uid = x.FisUid,
                    code = x.FisCode,
                    vessel = x.FisVsl.VslName,
                    returnAt = (DateTime?)x.FishingCompletion!.FcmActualReturnAt,
                })
                .ToListAsync();
            var outp = new List<object>();
            foreach (var x in list)
            {
                var (rev, com) = await svc.TripEconomicsAsync(x.uid, default);
                outp.Add(
                    new
                    {
                        x.uid,
                        x.code,
                        x.vessel,
                        x.returnAt,
                        revenue = Kz(rev),
                        commonCosts = Kz(com),
                    }
                );
            }
            return Results.Ok(outp);
        });

        var a = app.MapApiGroup("/ems/advances", "EMS — Remunerações")
            .RequireAuthorization(Policies.EmsRead);
        a.MapGet("/", async (HortoGestDbContext db, bool? open) =>
            Results.Ok(
                await db
                    .EmployeeAdvance.AsNoTracking()
                    .Where(x =>
                        !x.EadIsDeleted && (open != true || x.PayrollAdvanceDeduction == null)
                    )
                    .OrderByDescending(x => x.EadAdvanceDate)
                    .Take(300)
                    .Select(x => new
                    {
                        uid = x.EadUid,
                        employeeId = x.EadEmpId,
                        employee = x.EadEmp.EmpFullName,
                        date = x.EadAdvanceDate,
                        amount = x.EadAmount,
                        reason = x.EadReason,
                        settledRunId = x.PayrollAdvanceDeduction != null
                            ? (int?)x.PayrollAdvanceDeduction.PadPyi.PyiPyrId
                            : null,
                    })
                    .ToListAsync()
            )
        );

        a.MapPost("/", async (AdvanceInput i, AdvanceService svc, ClaimsPrincipal user) =>
                Results.Created("", new { uid = await svc.AdvanceAsync(i, user.UserId()!.Value) })
            )
            .RequireAuthorization(Policies.EmsFinance);

        a.MapDelete("/{uid:guid}", async (Guid uid, AdvanceService svc) =>
            {
                await svc.DeleteAdvanceAsync(uid);
                return Results.NoContent();
            })
            .RequireAuthorization(Policies.EmsFinance);

    }

    // ================================================================================= resultados (EMS-RF-009)
    private static void MapResults(IEndpointRouteBuilder app)
    {
        var g = app.MapApiGroup("/ems/profit-distributions", "EMS — Resultados")
            .RequireAuthorization(Policies.EmsRead);
        g.MapGet("/", async (HortoGestDbContext db, int? vesselId) =>
            Results.Ok(
                await db
                    .ProfitDistribution.AsNoTracking()
                    .Where(d => vesselId == null || d.PdsVslId == vesselId)
                    .OrderByDescending(d => d.PdsPeriodEnd)
                    .Select(d => new
                    {
                        id = d.PdsId,
                        vesselId = d.PdsVslId,
                        vessel = d.PdsVsl.VslName,
                        periodStart = d.PdsPeriodStart,
                        periodEnd = d.PdsPeriodEnd,
                        revenue = d.PdsRevenueAoa,
                        expenses = d.PdsExpensesAoa,
                        result = d.PdsResultAoa,
                        retained = d.PdsRetainedAoa,
                        distributable = d.PdsDistributableAoa,
                        status = d.PdsStatus,
                    })
                    .ToListAsync()
            )
        );

        g.MapGet("/{id:int}", async (int id, HortoGestDbContext db) =>
        {
            var d = await db
                .ProfitDistribution.AsNoTracking()
                .Where(x => x.PdsId == id)
                .Select(x => new
                {
                    id = x.PdsId,
                    vesselId = x.PdsVslId,
                    vessel = x.PdsVsl.VslName,
                    periodStart = x.PdsPeriodStart,
                    periodEnd = x.PdsPeriodEnd,
                    revenue = x.PdsRevenueAoa,
                    expenses = x.PdsExpensesAoa,
                    result = x.PdsResultAoa,
                    retained = x.PdsRetainedAoa,
                    distributable = x.PdsDistributableAoa,
                    status = x.PdsStatus,
                    remarks = x.PdsRemarks,
                    createdBy = x.PdsCreatedBy,
                    approvedBy = x.PdsApprovedByNavigation != null
                        ? x.PdsApprovedByNavigation.UsrDisplayName
                        : null,
                    approvedAt = x.PdsApprovedAt,
                    shares = x
                        .ProfitDistributionShare.OrderByDescending(s => s.PdhSharePercent)
                        .Select(s => new
                        {
                            partnerId = s.PdhCppId,
                            partner = s.PdhCpp.CppCpy.CpyName,
                            sharePercent = s.PdhSharePercent,
                            amount = s.PdhAmountAoa,
                            paidAt = s.PdhPaidAt,
                            iban = s.PdhBka != null ? s.PdhBka.BkaIban : null,
                            reference = s.PdhReference,
                        })
                        .ToList(),
                })
                .FirstOrDefaultAsync();
            return d is null ? Problems.NotFound("Distribuição") : Results.Ok(d);
        });

        var f = g.MapGroup("").RequireAuthorization(Policies.EmsFinance);
        f.MapPost("/preview", async (DistributionInput i, ProfitService svc) =>
            Results.Ok(await svc.PreviewAsync(i))
        );

        f.MapPost("/", async (DistributionInput i, ProfitService svc) =>
            Results.Created("", new { id = await svc.SaveDistributionAsync(i) })
        );

        f.MapPost(
            "/{id:int}/shares/{partnerId:int}/pay",
            async (int id, int partnerId, SharePaymentInput i, ProfitService svc) =>
            {
                await svc.PayShareAsync(id, partnerId, i);
                return Results.NoContent();
            }
        );

        f.MapPost("/{id:int}/cancel", async (int id, ProfitService svc) =>
        {
            await svc.CancelAsync(id);
            return Results.NoContent();
        });

        g.MapPost("/{id:int}/approve", async (int id, ProfitService svc, ClaimsPrincipal user) =>
            {
                await svc.ApproveAsync(id, user.UserId()!.Value);
                return Results.NoContent();
            })
            .RequireAuthorization(Policies.EmsManagement);
    }

    // ================================================================================= relatórios (EMS-RF-011)
    private static void MapReports(IEndpointRouteBuilder app)
    {
        var g = app.MapApiGroup("/ems/reports", "EMS — Relatórios")
            .RequireAuthorization(Policies.EmsRead);
        g.MapGet("/summary", async (HortoGestDbContext db) =>
        {
            var today = Today();
            var month = new DateOnly(today.Year, today.Month, 1);
            var valid = db
                .VwExpenseCost.AsNoTracking()
                .Where(c => c.ExpStatus == "APPROVED" || c.ExpStatus == "PAID");
            return Results.Ok(
                new
                {
                    toApprove = new
                    {
                        count = await db.Expense.CountAsync(e =>
                            e.StatusView!.Status == "SUBMITTED"
                        ),
                        amount = await db
                            .Expense.Where(e => e.StatusView!.Status == "SUBMITTED")
                            .SumAsync(e => (decimal?)e.ExpAmountAoa)
                            ?? 0,
                    },
                    drafts = await db.Expense.CountAsync(e =>
                        e.StatusView!.Status == "DRAFT" && !e.ExpIsDeleted
                    ),
                    toPay = new
                    {
                        count = await db.Expense.CountAsync(e =>
                            e.StatusView!.Status == "APPROVED"
                        ),
                        amount = await db
                            .VwExpenseCost.Where(c => c.ExpStatus == "APPROVED")
                            .SumAsync(c =>
                                (decimal?)(
                                    (c.ExpGrossAmount - c.PaidAmount)
                                    * (c.ExpAmountAoa / c.ExpGrossAmount)
                                )
                            )
                            ?? 0,
                        overdue = await db.Expense.CountAsync(e =>
                            e.StatusView!.Status == "APPROVED" && e.ExpDueDate < today
                        ),
                    },
                    month = new
                    {
                        cost = await valid
                            .Where(c => c.ExpExpenseDate >= month)
                            .SumAsync(c => c.CostAoa)
                            ?? 0,
                        capex = await valid
                            .Where(c => c.ExpExpenseDate >= month && c.ExpCostClass == "CAPEX")
                            .SumAsync(c => c.CostAoa)
                            ?? 0,
                        opex = await valid
                            .Where(c => c.ExpExpenseDate >= month && c.ExpCostClass == "OPEX")
                            .SumAsync(c => c.CostAoa)
                            ?? 0,
                    },
                    payrollDrafts = await db.PayrollRun.CountAsync(r => r.PyrStatus == "DRAFT"),
                    distributionsToApprove = await db.ProfitDistribution.CountAsync(d =>
                        d.PdsStatus == "DRAFT"
                    ),
                }
            );
        });

        g.MapGet(
            "/costs",
            async (
                HortoGestDbContext db,
                DateOnly from,
                DateOnly to,
                string groupBy = "category"
            ) =>
            {
                var rows = await db
                    .VwExpenseCost.AsNoTracking()
                    .Where(c =>
                        (c.ExpStatus == "APPROVED" || c.ExpStatus == "PAID")
                        && c.ExpExpenseDate >= from
                        && c.ExpExpenseDate <= to
                    )
                    .Join(
                        db.Expense,
                        c => c.ExpUid,
                        e => e.ExpUid,
                        (c, e) =>
                            new CostLine(
                                c.ExpExpenseDate!.Value,
                                c.CostAoa ?? 0,
                                c.ExpAmountAoa ?? 0,
                                c.ExpCostClass!,
                                e.ExpExc.ExcName,
                                e.ExpCct.CctName,
                                e.ExpVsl != null ? e.ExpVsl.VslName : "(sem embarcação)",
                                e.ExpFisU != null ? e.ExpFisU.FisCode : "(sem pesca)",
                                e.ExpCsu != null ? e.ExpCsu.CsuCpy.CpyName : "(sem fornecedor)"
                            )
                    )
                    .ToListAsync();
                Func<CostLine, string> key = groupBy switch
                {
                    "costCenter" => r => r.CostCenter,
                    "vessel" => r => r.Vessel,
                    "fishing" => r => r.Fishing,
                    "supplier" => r => r.Supplier,
                    "month" => r => r.Date.ToString("yyyy-MM"),
                    "class" => r => r.CostClass,
                    _ => r => r.Category,
                };
                return Results.Ok(
                    rows.GroupBy(key)
                        .Select(gr => new CostRow(
                            gr.Key,
                            gr.Count(),
                            gr.Sum(r => r.AmountAoa),
                            gr.Sum(r => r.CostAoa),
                            gr.Where(r => r.CostClass == "CAPEX").Sum(r => r.CostAoa),
                            gr.Where(r => r.CostClass == "OPEX").Sum(r => r.CostAoa)
                        ))
                        .OrderBy(r => groupBy == "month" ? r.Key : "")
                        .ThenByDescending(r => r.CostAoa)
                        .ToList()
                );
            }
        );

        g.MapGet("/trips", async (HortoGestDbContext db, int? vesselId) =>
            Results.Ok(
                await db
                    .VwTripEconomics.AsNoTracking()
                    .Where(t => vesselId == null || t.FisVslId == vesselId)
                    .OrderByDescending(t => t.TripDate)
                    .Take(60)
                    .Select(t => new
                    {
                        uid = t.FisUid,
                        code = t.FisCode,
                        vesselId = t.FisVslId,
                        date = t.TripDate,
                        revenue = t.RevenueNet,
                        costs = t.DirectCosts,
                        margin = t.Margin,
                        marginPct = t.MarginPct,
                        catchKg = t.EstCatchKg,
                        fuelLitres = t.FuelLitres,
                    })
                    .ToListAsync()
            )
        );

        // exportação para o contabilista: uma linha por despesa aprovada/paga (CSV ; UTF-8 com BOM, abre no Excel em pt)
        g.MapGet("/export.csv", async (HortoGestDbContext db, DateOnly from, DateOnly to) =>
        {
            var rows = await db
                .Expense.AsNoTracking()
                .Where(e =>
                    (e.StatusView!.Status == "APPROVED" || e.StatusView!.Status == "PAID")
                    && e.ExpExpenseDate >= from
                    && e.ExpExpenseDate <= to
                )
                .OrderBy(e => e.ExpExpenseDate)
                .ThenBy(e => e.ExpCode)
                .Select(e => new
                {
                    e.ExpCode,
                    e.ExpExpenseDate,
                    Pgc = e.ExpExc.ExcPgcAccount,
                    Category = e.ExpExc.ExcName,
                    CostCenter = e.ExpCct.CctCode,
                    Vessel = e.ExpVsl != null ? e.ExpVsl.VslName : "",
                    Fishing = e.ExpFisU != null ? e.ExpFisU.FisCode : "",
                    Supplier = e.ExpCsu != null ? e.ExpCsu.CsuCpy.CpyName : "",
                    e.ExpSupplierTaxId,
                    e.ExpSupplierDocType,
                    e.ExpSupplierDocNo,
                    e.ExpDescription,
                    e.ExpNetAmount,
                    e.ExpTaxAmount,
                    e.ExpGrossAmount,
                    e.ExpCurCode,
                    e.ExpExchangeRate,
                    e.ExpAmountAoa,
                    e.ExpCostClass,
                    ExpStatus = e.StatusView!.Status,
                    Paid = e.ExpensePayment.Where(p => !p.EpyIsDeleted)
                        .Sum(p => (decimal?)p.EpyAmount)
                        ?? 0,
                    AgtResult = e.StatusView.AgtResult,
                    DeductibleTaxPct = e.StatusView.DeductibleTaxPct,
                })
                .ToListAsync();
            var pt = new NumberFormatInfo
            {
                NumberDecimalSeparator = ",",
                NumberGroupSeparator = "",
            }; // formato pt (vírgula decimal) sem depender de ICU
            static string Q(string? s) =>
                s is null ? ""
                : s.Contains(';') || s.Contains('"') || s.Contains('\n')
                    ? $"\"{s.Replace("\"", "\"\"")}\""
                : s;
            var sb = new StringBuilder(
                "Código;Data;Conta PGC;Categoria;Centro de custo;Embarcação;Pesca;Fornecedor;NIF fornecedor;Tipo doc.;N.º doc.;Descrição;Base;IVA;Total;Moeda;Câmbio;Total AOA;CAPEX/OPEX;Estado;Pago;Validação AGT;IVA dedutível %\r\n"
            );
            foreach (var r in rows)
                sb.AppendJoin(
                        ';',
                        [
                            r.ExpCode,
                            r.ExpExpenseDate.ToString("yyyy-MM-dd"),
                            Q(r.Pgc),
                            Q(r.Category),
                            r.CostCenter,
                            Q(r.Vessel),
                            r.Fishing,
                            Q(r.Supplier),
                            r.ExpSupplierTaxId ?? "",
                            r.ExpSupplierDocType,
                            Q(r.ExpSupplierDocNo),
                            Q(r.ExpDescription),
                            r.ExpNetAmount.ToString("F2", pt),
                            r.ExpTaxAmount.ToString("F2", pt),
                            r.ExpGrossAmount.ToString("F2", pt),
                            r.ExpCurCode,
                            r.ExpExchangeRate.ToString("0.########", pt),
                            r.ExpAmountAoa.ToString("F2", pt),
                            r.ExpCostClass,
                            r.ExpStatus,
                            r.Paid.ToString("F2", pt),
                            r.AgtResult switch
                            {
                                "ACCEPTED" => "C",
                                null => "",
                                _ => "R",
                            },
                            r.DeductibleTaxPct?.ToString("0.##", pt) ?? "",
                        ]
                    )
                    .Append("\r\n");
            var bytes = Encoding
                .UTF8.GetPreamble()
                .Concat(Encoding.UTF8.GetBytes(sb.ToString()))
                .ToArray();
            return Results.File(
                bytes,
                "text/csv; charset=utf-8",
                $"despesas_{from:yyyyMMdd}_{to:yyyyMMdd}.csv"
            );
        });
    }
}
