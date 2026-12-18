/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using HortoGest.Api.Tests.Support;
using HortoGest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HortoGest.Api.Tests;

/// <summary>EMS (R3): despesas e aprovação, pagamentos, sugestões, recorrentes, câmbio, AGT, remunerações, quinhão, resultados, relatórios.</summary>
[Collection("api")]
public sealed class EmsTests(ApiFactory api)
{
    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="
    );

    private static async Task<string> UploadAsync(
        HttpClient c,
        byte[]? bytes = null,
        string name = "talao.png",
        HttpStatusCode expected = HttpStatusCode.Created
    )
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes ?? Png);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", name);
        form.Add(new StringContent("RECEIPT"), "category");
        var r = await (await c.PostAsync("/api/v1/plt/attachments", form)).Json(expected);
        return expected == HttpStatusCode.Created
            ? r["uid"]!.GetValue<string>()
            : string.Join(",", r.RuleIds());
    }

    private async Task<(
        int Fuel,
        int Ice,
        int Maint,
        int Victuals,
        int Other,
        int Fuel6,
        int Ice7
    )> RefsAsync()
    {
        await using var s = api.Services.CreateAsyncScope();
        var db = s.ServiceProvider.GetRequiredService<HortoGestDbContext>();
        int C(string code) =>
            db.ExpenseCategory.Where(x => x.ExcCode == code).Select(x => x.ExcId).First();
        int S(int cpy) =>
            db.CompanySupplier.Where(x => x.CsuCpyId == cpy).Select(x => x.CsuId).First();
        return (C("FUEL"), C("ICE"), C("MAINT"), C("VICTUALS"), C("OTHER"), S(6), S(7));
    }

    private static object Exp(
        int cat,
        decimal net,
        decimal tax = 0,
        int? vessel = 1,
        int? supplier = null,
        string? docType = null,
        string? docNo = null,
        string? receipt = null,
        decimal? qty = null,
        string? uom = null,
        string? currency = null,
        DateOnly? date = null,
        string desc = "Despesa de teste",
        Guid? eventUid = null
    ) =>
        new
        {
            categoryId = cat,
            expenseDate = date ?? DateOnly.FromDateTime(DateTime.UtcNow),
            description = desc,
            netAmount = net,
            taxAmount = tax,
            vesselId = vessel,
            supplierId = supplier,
            supplierDocType = docType,
            supplierDocNo = docNo,
            receiptUid = receipt,
            quantity = qty,
            uomCode = uom,
            currency,
            eventUid,
        };

    private static async Task<string> CreateAsync(HttpClient c, object body) =>
        (
            await (await c.PostAsJsonAsync("/api/v1/ems/expenses", body)).Json(
                HttpStatusCode.Created
            )
        )["uid"]!.GetValue<string>();

    private static async Task<JsonNode> GetAsync(HttpClient c, string uid) =>
        await (await c.GetAsync($"/api/v1/ems/expenses/{uid}")).Json();

    [Fact]
    public async Task Expense_flow_single_level_payments_and_final_states_EMSR_001_002_004()
    {
        var r = await RefsAsync();
        var mestre = await api.ClientAsync("mestre");
        var tes = await api.ClientAsync("tesouraria");
        var draft = await CreateAsync(
            mestre,
            Exp(
                r.Ice,
                120000,
                supplier: r.Ice7,
                docType: "VD",
                docNo: "VD GP/T-1",
                desc: "Gelo para a pesca"
            )
        );
        var noReceipt = await (
            await mestre.PostAsync($"/api/v1/ems/expenses/{draft}/submit", null)
        ).Json(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("EMSR-001", noReceipt.RuleIds());
        var receipt = await UploadAsync(mestre);
        await (
            await mestre.PutAsJsonAsync(
                $"/api/v1/ems/expenses/{draft}",
                Exp(
                    r.Ice,
                    120000,
                    supplier: r.Ice7,
                    docType: "VD",
                    docNo: "VD GP/T-1",
                    receipt: receipt,
                    desc: "Gelo para a pesca"
                )
            )
        ).Json(HttpStatusCode.NoContent);
        await (await mestre.PostAsync($"/api/v1/ems/expenses/{draft}/submit", null)).Json(
            HttpStatusCode.NoContent
        );
        var v = await GetAsync(tes, draft);
        Assert.Equal("SUBMITTED", v["expense"]!["status"]!.GetValue<string>());
        Assert.Single(v["levels"]!.AsArray());
        Assert.True(v["canDecide"]!.GetValue<bool>());
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await mestre.PostAsJsonAsync(
                    $"/api/v1/ems/expenses/{draft}/payments",
                    new { amount = 1, method = "NU" }
                )
            ).StatusCode
        );
        var toApprove = await (await tes.GetAsync("/api/v1/ems/expenses?toApprove=true")).Json();
        Assert.Contains(toApprove["items"]!.AsArray(), x => x!["uid"]!.GetValue<string>() == draft);
        // pagar antes de aprovar é recusado; aprovar; pagamentos parciais até ao total
        Assert.Contains(
            "EMSR-004",
            (
                await (
                    await tes.PostAsJsonAsync(
                        $"/api/v1/ems/expenses/{draft}/payments",
                        new { amount = 1000, method = "NU" }
                    )
                ).Json(HttpStatusCode.UnprocessableEntity)
            ).RuleIds()
        );
        await (
            await tes.PostAsJsonAsync(
                $"/api/v1/ems/expenses/{draft}/approve",
                new { comment = "ok" }
            )
        ).Json(HttpStatusCode.NoContent);
        Assert.Equal(
            "APPROVED",
            (await GetAsync(tes, draft))["expense"]!["status"]!.GetValue<string>()
        );
        await (
            await tes.PostAsJsonAsync(
                $"/api/v1/ems/expenses/{draft}/payments",
                new { amount = 20000, method = "NU" }
            )
        ).Json(HttpStatusCode.Created);
        Assert.Contains(
            "EMSR-004",
            (
                await (
                    await tes.PostAsJsonAsync(
                        $"/api/v1/ems/expenses/{draft}/payments",
                        new { amount = 100001, method = "NU" }
                    )
                ).Json(HttpStatusCode.UnprocessableEntity)
            ).RuleIds()
        );
        Assert.Contains(
            "EMS-RF-003",
            (
                await (
                    await tes.PostAsJsonAsync(
                        $"/api/v1/ems/expenses/{draft}/payments",
                        new { amount = 100000, method = "TB" }
                    )
                ).Json(HttpStatusCode.UnprocessableEntity)
            ).RuleIds()
        );
        await (
            await tes.PostAsJsonAsync(
                $"/api/v1/ems/expenses/{draft}/payments",
                new
                {
                    amount = 100000,
                    method = "TB",
                    reference = "TRF-1",
                    bankAccountId = 1,
                }
            )
        ).Json(HttpStatusCode.Created);
        var paid = await GetAsync(tes, draft);
        Assert.Equal("PAID", paid["expense"]!["status"]!.GetValue<string>());
        Assert.Equal(0m, paid["open"]!.GetValue<decimal>());
        Assert.Contains(
            "EMSR-004",
            (
                await (
                    await tes.PostAsJsonAsync(
                        $"/api/v1/ems/expenses/{draft}/cancel",
                        new { reason = "engano" }
                    )
                ).Json(HttpStatusCode.UnprocessableEntity)
            ).RuleIds()
        );
        // o mesmo documento do mesmo fornecedor não pode ser registado duas vezes (EMSR-009)
        Assert.Contains(
            "EMSR-009",
            (
                await (
                    await mestre.PostAsJsonAsync(
                        "/api/v1/ems/expenses",
                        Exp(r.Ice, 5, supplier: r.Ice7, docType: "VD", docNo: "VD GP/T-1")
                    )
                ).Json(HttpStatusCode.UnprocessableEntity)
            ).RuleIds()
        );
    }

    [Fact]
    public async Task Two_level_approval_and_segregation_of_duties_EMSR_002_003_006()
    {
        var r = await RefsAsync();
        var gestor = await api.ClientAsync("gestor");
        var tes = await api.ClientAsync("tesouraria");
        var dir = await api.ClientAsync("direcao");
        var receipt = await UploadAsync(gestor);
        var noLitres = await CreateAsync(
            gestor,
            Exp(
                r.Fuel,
                800000,
                112000,
                supplier: r.Fuel6,
                docType: "FT",
                docNo: "FT CP/T-2",
                receipt: receipt,
                desc: "Gasóleo"
            )
        );
        Assert.Contains(
            "EMSR-006",
            (
                await (
                    await gestor.PostAsync($"/api/v1/ems/expenses/{noLitres}/submit", null)
                ).Json(HttpStatusCode.UnprocessableEntity)
            ).RuleIds()
        );
        await (
            await gestor.PutAsJsonAsync(
                $"/api/v1/ems/expenses/{noLitres}",
                Exp(
                    r.Fuel,
                    800000,
                    112000,
                    supplier: r.Fuel6,
                    docType: "FT",
                    docNo: "FT CP/T-2",
                    receipt: receipt,
                    qty: 2000,
                    uom: "LTR",
                    desc: "Gasóleo"
                )
            )
        ).Json(HttpStatusCode.NoContent);
        await (await gestor.PostAsync($"/api/v1/ems/expenses/{noLitres}/submit", null)).Json(
            HttpStatusCode.NoContent
        );
        var v = await GetAsync(tes, noLitres);
        Assert.Equal(
            ["FINANCE", "MANAGEMENT"],
            v["levels"]!.AsArray().Select(x => x!["role"]!.GetValue<string>())
        );
        Assert.Equal(
            HttpStatusCode.UnprocessableEntity,
            (
                await dir.PostAsJsonAsync($"/api/v1/ems/expenses/{noLitres}/approve", new { })
            ).StatusCode
        ); // nível 1 é do Financeiro
        await (await tes.PostAsJsonAsync($"/api/v1/ems/expenses/{noLitres}/approve", new { })).Json(
            HttpStatusCode.NoContent
        );
        Assert.Equal(
            "SUBMITTED",
            (await GetAsync(tes, noLitres))["expense"]!["status"]!.GetValue<string>()
        );
        Assert.Contains(
            "EMSR-003",
            (
                await (
                    await tes.PostAsJsonAsync($"/api/v1/ems/expenses/{noLitres}/approve", new { })
                ).Json(HttpStatusCode.UnprocessableEntity)
            ).RuleIds()
        );
        await (
            await dir.PostAsJsonAsync(
                $"/api/v1/ems/expenses/{noLitres}/approve",
                new { comment = "Consumo normal" }
            )
        ).Json(HttpStatusCode.NoContent);
        var done = await GetAsync(dir, noLitres);
        Assert.Equal("APPROVED", done["expense"]!["status"]!.GetValue<string>());
        Assert.Equal(2, done["expense"]!["approvals"]!.AsArray().Count);
        Assert.Equal(800000m, done["costAoa"]!.GetValue<decimal>()); // IVA da fatura dedutível

        // quem submete não aprova a própria despesa
        var own = await CreateAsync(
            tes,
            Exp(
                r.Other,
                1000,
                vessel: null,
                receipt: await UploadAsync(tes),
                desc: "Material de escritório"
            )
        );
        await (await tes.PostAsync($"/api/v1/ems/expenses/{own}/submit", null)).Json(
            HttpStatusCode.NoContent
        );
        Assert.Contains(
            "EMSR-002",
            (
                await (
                    await tes.PostAsJsonAsync($"/api/v1/ems/expenses/{own}/approve", new { })
                ).Json(HttpStatusCode.UnprocessableEntity)
            ).RuleIds()
        );
        // rejeição exige motivo; volta a rascunho e nova submissão (ronda 2)
        var fin2 = await api.ClientAsync("direcao");
        Assert.Equal(
            HttpStatusCode.UnprocessableEntity,
            (await fin2.PostAsJsonAsync($"/api/v1/ems/expenses/{own}/reject", new { })).StatusCode
        );
        await using (var s = api.Services.CreateAsyncScope())
        {
            var db = s.ServiceProvider.GetRequiredService<HortoGestDbContext>();
            var dirId = await db
                .AppUser.Where(u => u.UsrUsername == "direcao")
                .Select(u => u.UsrId)
                .FirstAsync();
            var svc =
                s.ServiceProvider.GetRequiredService<HortoGest.Modules.Ems.Services.ApprovalService>();
            await svc.DecideAsync(
                Guid.Parse(own),
                false,
                "Falta o NIF do fornecedor",
                dirId,
                new HashSet<string> { "FINANCE" }
            );
        }
        var rej = await GetAsync(tes, own);
        Assert.Equal("REJECTED", rej["expense"]!["status"]!.GetValue<string>());
        await (await tes.PostAsync($"/api/v1/ems/expenses/{own}/reopen", null)).Json(
            HttpStatusCode.NoContent
        );
        await (await tes.PostAsync($"/api/v1/ems/expenses/{own}/submit", null)).Json(
            HttpStatusCode.NoContent
        );
        Assert.Equal(2, (await GetAsync(tes, own))["expense"]!["round"]!.GetValue<int>());
    }

    [Fact]
    public async Task Foreign_currency_maintenance_link_and_attachments_EMSR_005_010()
    {
        var r = await RefsAsync();
        var tes = await api.ClientAsync("tesouraria");
        var usd = await CreateAsync(
            tes,
            Exp(
                r.Other,
                100,
                vessel: null,
                currency: "USD",
                desc: "Subscrição de API meteorológica"
            )
        );
        var e = (await GetAsync(tes, usd))["expense"]!;
        Assert.True(e["exchangeRate"]!.GetValue<decimal>() > 800);
        Assert.Equal(
            Math.Round(100 * e["exchangeRate"]!.GetValue<decimal>(), 2),
            e["amountAoa"]!.GetValue<decimal>()
        );
        Assert.Contains(
            "EMSR-005",
            (
                await (
                    await tes.PostAsJsonAsync(
                        "/api/v1/ems/expenses",
                        Exp(
                            r.Other,
                            100,
                            vessel: null,
                            currency: "EUR",
                            date: DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-200))
                        )
                    )
                ).Json(HttpStatusCode.UnprocessableEntity)
            ).RuleIds()
        );
        var maint = await CreateAsync(
            tes,
            Exp(r.Maint, 5000, receipt: await UploadAsync(tes), desc: "Peças")
        );
        Assert.Contains(
            "EMSR-010",
            (
                await (await tes.PostAsync($"/api/v1/ems/expenses/{maint}/submit", null)).Json(
                    HttpStatusCode.UnprocessableEntity
                )
            ).RuleIds()
        );
        Assert.Contains(
            "PLT-RF-010",
            await UploadAsync(
                tes,
                "isto não é uma imagem"u8.ToArray(),
                "x.txt",
                HttpStatusCode.UnprocessableEntity
            )
        );
        var att = await tes.GetAsync($"/api/v1/plt/attachments/{await UploadAsync(tes)}");
        Assert.Equal("image/png", att.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task Suggested_expenses_from_events_licenses_and_recurring_EMS_RF_006_FPS_RF_007()
    {
        await using var s = api.Services.CreateAsyncScope();
        var db = s.ServiceProvider.GetRequiredService<HortoGestDbContext>();
        Assert.True(
            await db.Expense.AnyAsync(e =>
                e.ExpOrigin == "EVENT"
                && e.ExpVseUid == Guid.Parse("01926000-0000-7000-8000-000000000e01")
                && e.StatusView!.Status == "DRAFT"
            )
        );
        Assert.True(
            await db.Expense.AnyAsync(e =>
                e.ExpOrigin == "LICENSE" && e.ExpVceId != null && e.ExpAmountAoa == 1250000
            )
        );
        Assert.True(
            await db.Expense.AnyAsync(e =>
                e.ExpOrigin == "RECURRING" && e.ExpRecurringRexId != null
            )
        );
        Assert.True(
            await db.RecurringExpense.AllAsync(r =>
                r.RexNextDueDate > DateOnly.FromDateTime(DateTime.UtcNow)
            )
        );
        // concluir a reparação em curso gera a despesa pelo evento (outbox → handler)
        var gestor = await api.ClientAsync("gestor");
        await (
            await gestor.PostAsJsonAsync(
                "/api/v1/fps/events/01926000-0000-7000-8000-000000000e02/complete",
                new { costImpact = 1300000, result = "OK" }
            )
        ).Json();
        var dispatcher = api.Services.GetRequiredService<HortoGest.Platform.OutboxDispatcher>();
        while (await dispatcher.DispatchAsync(50) > 0) { }
        var exp = await db
            .Expense.AsNoTracking()
            .FirstAsync(e => e.ExpVseUid == Guid.Parse("01926000-0000-7000-8000-000000000e02"));
        Assert.Equal(1300000m, exp.ExpNetAmount);
        Assert.Equal(
            "MAINT",
            await db
                .ExpenseCategory.Where(c => c.ExcId == exp.ExpExcId)
                .Select(c => c.ExcCode)
                .FirstAsync()
        );
        Assert.Equal(1, await db.Expense.CountAsync(e => e.ExpVseUid == exp.ExpVseUid)); // idempotente
    }

    [Fact]
    public async Task Supplier_invoice_validated_at_agt_and_suppliers_EMS_RF_004_010()
    {
        var r = await RefsAsync();
        var tes = await api.ClientAsync("tesouraria");
        var ft = await CreateAsync(
            tes,
            Exp(
                r.Fuel,
                400000,
                56000,
                supplier: r.Fuel6,
                docType: "FT",
                docNo: "FT CP/AGT-1",
                qty: 1000,
                uom: "LTR"
            )
        );
        await (
            await tes.PostAsJsonAsync(
                $"/api/v1/ems/expenses/{ft}/agt-validation",
                new { action = "C", deductibleTaxPct = 50 }
            )
        ).Json(HttpStatusCode.NoContent);
        var v = await GetAsync(tes, ft);
        Assert.Equal("C", v["expense"]!["agtValidation"]!.GetValue<string>());
        Assert.Equal(28000m, v["deductibleVatAoa"]!.GetValue<decimal>());
        Assert.Equal(428000m, v["costAoa"]!.GetValue<decimal>());
        Assert.Contains(
            "EMS-RF-004",
            (
                await (
                    await tes.PostAsJsonAsync(
                        "/api/v1/ems/suppliers",
                        new { name = "Sem NIF, Lda." }
                    )
                ).Json(HttpStatusCode.UnprocessableEntity)
            ).RuleIds()
        );
        Assert.Contains(
            "EMS-RF-004",
            (
                await (
                    await tes.PostAsJsonAsync(
                        "/api/v1/ems/suppliers",
                        new
                        {
                            name = "Ferragens do Porto",
                            taxId = "5417000099",
                            iban = "AO07000000000000000000001",
                            bankId = 1,
                        }
                    )
                ).Json(HttpStatusCode.UnprocessableEntity)
            ).RuleIds()
        );
        var sup = (
            await (
                await tes.PostAsJsonAsync(
                    "/api/v1/ems/suppliers",
                    new
                    {
                        name = "Fantasma, Lda.",
                        taxId = "000000000",
                        paymentTermDays = 30,
                        iban = "AO09004000003512345678199",
                        bankId = 1,
                    }
                )
            ).Json(HttpStatusCode.Created)
        )["id"]!.GetValue<int>();
        Assert.Contains(
            "EMS-RF-004",
            (
                await (
                    await tes.PostAsJsonAsync(
                        "/api/v1/ems/suppliers",
                        new { name = "Outro", taxId = "000000000" }
                    )
                ).Json(HttpStatusCode.UnprocessableEntity)
            ).RuleIds()
        );
        var bad = await CreateAsync(
            tes,
            Exp(r.Other, 1000, vessel: null, supplier: sup, docType: "FT", docNo: "FT F/1")
        );
        var be = (await GetAsync(tes, bad))["expense"]!;
        Assert.Equal(
            DateOnly
                .Parse(be["expenseDate"]!.GetValue<string>())
                .AddDays(30)
                .ToString("yyyy-MM-dd"),
            be["dueDate"]!.GetValue<string>()
        ); // prazo do fornecedor
        Assert.Contains(
            "EMS-RF-010",
            (
                await (
                    await tes.PostAsJsonAsync(
                        $"/api/v1/ems/expenses/{bad}/agt-validation",
                        new { action = "C" }
                    )
                ).Json(HttpStatusCode.UnprocessableEntity)
            ).RuleIds()
        );
    }

    /// <summary>
    /// ADR-055: a aprovação das remunerações coordena vários donos (despesas, aprovações, pagamento, vales, processamento)
    /// numa só transação — uma falha no meio não deixa nada gravado.
    /// </summary>
    [Fact]
    public async Task Payroll_approval_across_owners_is_all_or_nothing_ADR_055()
    {
        var tes = await api.ClientAsync("tesouraria");
        var dir = await api.ClientAsync("direcao");
        var month = DateTime.UtcNow.AddMonths(-3); // mês sem outros processamentos nos testes
        var lastDay = new DateOnly(month.Year, month.Month, 1).AddMonths(1).AddDays(-1);
        var adv = (
            await (
                await tes.PostAsJsonAsync(
                    "/api/v1/ems/advances",
                    new
                    {
                        employeeId = 14,
                        date = lastDay,
                        amount = 30000,
                        reason = "Vale (teste de atomicidade)",
                        method = "NU",
                    }
                )
            ).Json(HttpStatusCode.Created)
        )["uid"]!.GetValue<string>();
        var id = (
            await (
                await tes.PostAsJsonAsync(
                    "/api/v1/ems/payroll-runs/monthly",
                    new { year = month.Year, month = month.Month }
                )
            ).Json(HttpStatusCode.Created)
        )["id"]!.GetValue<int>();
        Assert.Contains(
            (await (await tes.GetAsync($"/api/v1/ems/payroll-runs/{id}")).Json())[
                "items"
            ]!.AsArray(),
            x => x!["advances"]!.GetValue<decimal>() > 0
        );

        async Task<(int Expenses, int Approvals, int Payments, int Advances)> CountsAsync()
        {
            await using var s = api.Services.CreateAsyncScope();
            var db = s.ServiceProvider.GetRequiredService<HortoGestDbContext>();
            return (
                await db.Expense.CountAsync(e => e.ExpOrigin == "PAYROLL"),
                await db.ExpenseApproval.CountAsync(),
                await db.ExpensePayment.CountAsync(),
                await db.EmployeeAdvance.CountAsync(a => a.EadEmpId == 14)
            );
        }
        async Task NuActiveAsync(bool active)
        {
            await using var s = api.Services.CreateAsyncScope();
            await s
                .ServiceProvider.GetRequiredService<HortoGestDbContext>()
                .PaymentMethod.Where(m => m.PmtCode == "NU")
                .ExecuteUpdateAsync(x => x.SetProperty(m => m.PmtIsActive, active));
        }

        var before = await CountsAsync();
        // o pagamento por compensação dos vales (2.º dono) falha: o meio NU fica inativo
        await NuActiveAsync(false);
        try
        {
            var fail = await (
                await dir.PostAsync($"/api/v1/ems/payroll-runs/{id}/approve", null)
            ).Json(HttpStatusCode.UnprocessableEntity);
            Assert.Contains("EMS-RF-003", fail.RuleIds());
        }
        finally
        {
            await NuActiveAsync(true);
        }
        // nem as despesas e aprovações já criadas pelos passos anteriores, nem pagamentos, nem vales novos
        Assert.Equal(before, await CountsAsync());
        Assert.Equal(
            "DRAFT",
            (await (await tes.GetAsync($"/api/v1/ems/payroll-runs/{id}")).Json())[
                "status"
            ]!.GetValue<string>()
        );

        // limpeza: anular o processamento devolve o vale (sem desconto), que pode então ser eliminado
        await (await tes.PostAsync($"/api/v1/ems/payroll-runs/{id}/cancel", null)).Json(
            HttpStatusCode.NoContent
        );
        await (await tes.DeleteAsync($"/api/v1/ems/advances/{adv}")).Json(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Monthly_payroll_with_inss_irt_and_advances_EMS_RF_007_008()
    {
        var tes = await api.ClientAsync("tesouraria");
        var dir = await api.ClientAsync("direcao");
        var prev = DateTime.UtcNow.AddMonths(-1);
        var lastDay = new DateOnly(prev.Year, prev.Month, 1).AddMonths(1).AddDays(-1);
        await (
            await tes.PostAsJsonAsync(
                "/api/v1/ems/advances",
                new
                {
                    employeeId = 14,
                    date = lastDay,
                    amount = 50000,
                    reason = "Vale",
                    method = "NU",
                }
            )
        ).Json(HttpStatusCode.Created);
        // vales da Teresa em aberto até ao fim do mês processado (os dados de demonstração deslocam-se com a data)
        var teresaAdv = (await (await tes.GetAsync("/api/v1/ems/advances?open=true")).Json())
            .AsArray()
            .Where(x =>
                x!["employeeId"]!.GetValue<int>() == 15
                && DateOnly.Parse(x["date"]!.GetValue<string>()) <= lastDay
            )
            .Sum(x => x!["amount"]!.GetValue<decimal>());
        var id = (
            await (
                await tes.PostAsJsonAsync(
                    "/api/v1/ems/payroll-runs/monthly",
                    new { year = prev.Year, month = prev.Month }
                )
            ).Json(HttpStatusCode.Created)
        )["id"]!.GetValue<int>();
        Assert.Contains(
            "EMS-RF-007",
            (
                await (
                    await tes.PostAsJsonAsync(
                        "/api/v1/ems/payroll-runs/monthly",
                        new { year = prev.Year, month = prev.Month }
                    )
                ).Json(HttpStatusCode.UnprocessableEntity)
            ).RuleIds()
        );
        var run = await (await tes.GetAsync($"/api/v1/ems/payroll-runs/{id}")).Json();
        var items = run["items"]!.AsArray();
        var ana = items.First(i => i!["number"]!.GetValue<string>() == "E014")!;
        var teresa = items.First(i => i!["number"]!.GetValue<string>() == "E015")!;
        Assert.Equal(
            (13500m, 36000m, 75185m, 50000m, 311315m),
            (
                ana["inssEmployee"]!.GetValue<decimal>(),
                ana["inssEmployer"]!.GetValue<decimal>(),
                ana["irt"]!.GetValue<decimal>(),
                ana["advances"]!.GetValue<decimal>(),
                ana["net"]!.GetValue<decimal>()
            )
        );
        // um vale da Teresa posterior ao mês processado fica para o processamento seguinte
        Assert.Equal(
            (5400m, 16436m, teresaAdv, 158164m - teresaAdv),
            (
                teresa["inssEmployee"]!.GetValue<decimal>(),
                teresa["irt"]!.GetValue<decimal>(),
                teresa["advances"]!.GetValue<decimal>(),
                teresa["net"]!.GetValue<decimal>()
            )
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await tes.PostAsync($"/api/v1/ems/payroll-runs/{id}/approve", null)).StatusCode
        );
        await (await dir.PostAsync($"/api/v1/ems/payroll-runs/{id}/approve", null)).Json(
            HttpStatusCode.NoContent
        );
        await using (var s = api.Services.CreateAsyncScope())
        {
            var db = s.ServiceProvider.GetRequiredService<HortoGestDbContext>();
            Assert.True(
                await db.EmployeeAdvance.AnyAsync(a =>
                    a.EadEmpId == 14 && a.PayrollAdvanceDeduction != null
                )
            );
            Assert.Equal(
                teresaAdv == 0,
                await db.EmployeeAdvance.AnyAsync(a =>
                    a.EadEmpId == 15 && a.PayrollAdvanceDeduction == null
                )
            );
            Assert.True(
                await db.Expense.AnyAsync(e =>
                    e.ExpOrigin == "PAYROLL"
                    && e.ExpDescription.StartsWith("Adiantamentos")
                    && e.StatusView!.Status == "PAID"
                    && e.ExpGrossAmount == 50000 + teresaAdv
                )
            );
            Assert.Equal(
                2,
                await db.PayrollItem.CountAsync(p =>
                    p.PyiPyrId == id && p.PyiExpU!.StatusView!.Status == "APPROVED"
                )
            );
            Assert.True(
                await db.Expense.AnyAsync(e =>
                    e.ExpOrigin == "PAYROLL"
                    && e.ExpDescription.StartsWith("INSS")
                    && e.ExpGrossAmount == 13500 + 36000 + 75185 + 5400 + 14400 + 16436
                )
            );
        }
        Assert.Equal(
            2,
            (
                await (
                    await tes.PostAsJsonAsync(
                        $"/api/v1/ems/payroll-runs/{id}/pay",
                        new
                        {
                            method = "TB",
                            bankAccountId = 1,
                            reference = "SAL-LOTE-1",
                        }
                    )
                ).Json()
            )["paid"]!.GetValue<int>()
        );
        Assert.Equal(
            "PAID",
            (await (await tes.GetAsync($"/api/v1/ems/payroll-runs/{id}")).Json())[
                "status"
            ]!.GetValue<string>()
        );
    }

    [Fact]
    public async Task Catch_share_pool_split_by_points_EMSR_007()
    {
        var tes = await api.ClientAsync("tesouraria");
        var candidates = (
            await (await tes.GetAsync("/api/v1/ems/payroll-runs/catch-share-candidates")).Json()
        ).AsArray();
        var fis = candidates.First(c => c!["revenue"]!.GetValue<decimal>() > 0)!;
        var res = await (
            await tes.PostAsJsonAsync(
                "/api/v1/ems/payroll-runs/catch-share",
                new { fishingUid = fis["uid"]!.GetValue<string>() }
            )
        ).Json(HttpStatusCode.Created);
        Assert.Contains(res["warnings"]!.AsArray(), w =>
            w!.GetValue<string>().Contains("FSS-RF-014")
        );
        var run = await (await tes.GetAsync($"/api/v1/ems/payroll-runs/{res["id"]}")).Json();
        var rev = ExpenseCents(run["netRevenue"]!);
        var com = ExpenseCents(run["commonCosts"]!);
        Assert.Equal(fis["revenue"]!.GetValue<decimal>(), run["netRevenue"]!.GetValue<decimal>());
        var pool = HortoGest.Domain.Ems.EmsRules.CrewSharePool(rev, com, 40m);
        Assert.Equal(pool, ExpenseCents(run["pool"]!));
        var items = run["items"]!.AsArray();
        Assert.Equal(pool, items.Sum(i => ExpenseCents(i!["gross"]!))); // maior resto ao cêntimo
        var master = items.First(i => i!["number"]!.GetValue<string>() == "E001")!;
        var sailor = items.First(i => i!["number"]!.GetValue<string>() == "E005")!;
        Assert.True(
            Math.Abs(
                master["gross"]!.GetValue<decimal>() - 3 * sailor["gross"]!.GetValue<decimal>()
            ) < 0.05m
        ); // 3 pontos vs 1
        Assert.Contains(
            "EMS-RF-007",
            (
                await (
                    await tes.PostAsJsonAsync(
                        "/api/v1/ems/payroll-runs/catch-share",
                        new { fishingUid = fis["uid"]!.GetValue<string>() }
                    )
                ).Json(HttpStatusCode.UnprocessableEntity)
            ).RuleIds()
        );
    }

    private static long ExpenseCents(JsonNode n) => (long)Math.Round(n.GetValue<decimal>() * 100);

    [Fact]
    public async Task Profit_distribution_by_partner_shares_EMS_RF_009_EMSR_008()
    {
        var tes = await api.ClientAsync("tesouraria");
        var dir = await api.ClientAsync("direcao");
        var from = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-120));
        var to = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(1));
        // venda grande do lote da Hortomar I para o período ter resultado positivo
        var vend = await api.ClientAsync("vendedora");
        Guid lot;
        await using (var sc = api.Services.CreateAsyncScope())
            lot = await sc
                .ServiceProvider.GetRequiredService<HortoGestDbContext>()
                .Landing.Where(l => l.StatusView!.Status == "OPEN" && l.LndVslId == 1)
                .Select(l => l.LndUid)
                .FirstAsync();
        await (
            await vend.PostAsJsonAsync(
                "/api/v1/fss/documents",
                new
                {
                    uid = Guid.CreateVersion7(),
                    docType = "FR",
                    landingUid = lot,
                    lines = new[] { new { productId = 1, quantity = 300 } },
                }
            )
        ).Json(HttpStatusCode.Created);
        var p = await (
            await tes.PostAsJsonAsync(
                "/api/v1/ems/profit-distributions/preview",
                new
                {
                    vesselId = 1,
                    periodStart = from,
                    periodEnd = to,
                    retainedAmount = 100000,
                }
            )
        ).Json();
        var revenue = p["revenue"]!.GetValue<decimal>();
        var expenses = p["expenses"]!.GetValue<decimal>();
        Assert.True(revenue > 0 && expenses > 0);
        Assert.Equal(revenue - expenses, p["result"]!.GetValue<decimal>());
        var shares = p["shares"]!.AsArray();
        Assert.Equal([50m, 35m, 15m], shares.Select(s => s!["sharePercent"]!.GetValue<decimal>()));
        Assert.Equal(
            p["distributable"]!.GetValue<decimal>(),
            shares.Sum(s => s!["amount"]!.GetValue<decimal>())
        );
        Assert.Contains(
            "EMSR-008",
            (
                await (
                    await tes.PostAsJsonAsync(
                        "/api/v1/ems/profit-distributions/preview",
                        new
                        {
                            vesselId = 1,
                            periodStart = from,
                            periodEnd = to,
                            retainedAmount = 100000,
                            distributableAmount = Math.Max(
                                p["maxDistributable"]!.GetValue<decimal>(),
                                0
                            ) + 1,
                        }
                    )
                ).Json(HttpStatusCode.UnprocessableEntity)
            ).RuleIds()
        );
        Assert.True(p["distributable"]!.GetValue<decimal>() > 0, p.ToJsonString());
        var id = (
            await (
                await tes.PostAsJsonAsync(
                    "/api/v1/ems/profit-distributions",
                    new
                    {
                        vesselId = 1,
                        periodStart = from,
                        periodEnd = to,
                        retainedAmount = 100000,
                    }
                )
            ).Json(HttpStatusCode.Created)
        )["id"]!.GetValue<int>();
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await tes.PostAsync($"/api/v1/ems/profit-distributions/{id}/approve", null)).StatusCode
        );
        await (await dir.PostAsync($"/api/v1/ems/profit-distributions/{id}/approve", null)).Json(
            HttpStatusCode.NoContent
        );
        foreach (var sh in shares)
            await (
                await tes.PostAsJsonAsync(
                    $"/api/v1/ems/profit-distributions/{id}/shares/{sh!["partnerId"]}/pay",
                    new { reference = "TRF-DIV" }
                )
            ).Json(HttpStatusCode.NoContent);
        Assert.Equal(
            "PAID",
            (await (await tes.GetAsync($"/api/v1/ems/profit-distributions/{id}")).Json())[
                "status"
            ]!.GetValue<string>()
        );
        await using var s = api.Services.CreateAsyncScope();
        Assert.True(
            await s
                .ServiceProvider.GetRequiredService<HortoGestDbContext>()
                .OutboxMessage.AnyAsync(o => o.ObxEventType == "ems.distribution.approved.v1")
        );
    }

    [Fact]
    public async Task Reports_export_and_configuration_EMS_RF_005_011()
    {
        var tes = await api.ClientAsync("tesouraria");
        var from = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-90));
        var to = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
        var byCat = (
            await (
                await tes.GetAsync(
                    $"/api/v1/ems/reports/costs?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&groupBy=category"
                )
            ).Json()
        ).AsArray();
        Assert.Contains(byCat, x =>
            x!["key"]!.GetValue<string>() == "Combustível e lubrificantes"
            && x["costAoa"]!.GetValue<decimal>() > 0
        );
        var summary = await (await tes.GetAsync("/api/v1/ems/reports/summary")).Json();
        Assert.True(summary["toApprove"]!["count"]!.GetValue<int>() > 0);
        var csv = await tes.GetAsync(
            $"/api/v1/ems/reports/export.csv?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}"
        );
        Assert.True(csv.IsSuccessStatusCode, await csv.Content.ReadAsStringAsync());
        Assert.Equal("text/csv", csv.Content.Headers.ContentType!.MediaType);
        var text = await csv.Content.ReadAsStringAsync();
        Assert.StartsWith("Código;Data;Conta PGC", text.TrimStart('﻿'));
        Assert.Contains("Gasóleo", text);
        var trips = (
            await (await tes.GetAsync("/api/v1/ems/reports/trips?vesselId=1")).Json()
        ).AsArray();
        Assert.Contains(trips, t => t!["costs"]!.GetValue<decimal>() > 0);
        // configuração: só Administração/Direção/Financeiro; validações da tabela do IRT e das regras
        var mestre = await api.ClientAsync("mestre");
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await mestre.PostAsJsonAsync(
                    "/api/v1/ems/config/approval-rules",
                    new
                    {
                        minAmountAoa = 0,
                        approverRole = "FINANCE",
                        approvalLevel = 1,
                    }
                )
            ).StatusCode
        );
        Assert.Contains(
            "EMSR-003",
            (
                await (
                    await tes.PostAsJsonAsync(
                        "/api/v1/ems/config/approval-rules",
                        new
                        {
                            minAmountAoa = 10,
                            maxAmountAoa = 5,
                            approverRole = "FINANCE",
                            approvalLevel = 1,
                        }
                    )
                ).Json(HttpStatusCode.UnprocessableEntity)
            ).RuleIds()
        );
        Assert.Contains(
            "EMS-RF-007",
            (
                await (
                    await tes.PutAsJsonAsync(
                        "/api/v1/ems/config/irt",
                        new
                        {
                            validFrom = "2027-01-01",
                            brackets = new[]
                            {
                                new
                                {
                                    lowerAoa = 0,
                                    upperAoa = 100,
                                    fixedAoa = 0,
                                    ratePct = 0,
                                    excessOverAoa = 0,
                                },
                            },
                        }
                    )
                ).Json(HttpStatusCode.UnprocessableEntity)
            ).RuleIds()
        );
        Assert.Equal(
            11,
            (await (await tes.GetAsync("/api/v1/ems/config/irt")).Json()).AsArray().Count
        );
    }
}
