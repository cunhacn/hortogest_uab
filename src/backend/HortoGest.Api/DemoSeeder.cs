/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Identity;
using HortoGest.Infrastructure.Persistence;
using HortoGest.Infrastructure.Tenancy;
using HortoGest.Infrastructure.Tenancy.Catalog;
using HortoGest.Infrastructure.Tenancy.Provisioning;
using HortoGest.Infrastructure.Users;
using HortoGest.Modules.Ems.Contracts;
using HortoGest.Modules.Ems.Services;
using HortoGest.Modules.Fss.Contracts;
using HortoGest.Modules.Fss.Services;
using HortoGest.Platform.Devices;
using HortoGest.Platform.Files;
using HortoGest.Platform.Security;
using HortoGest.Platform.Tenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Api;

/// <summary>
/// Utilizadores e dispositivo de demonstração (apenas desenvolvimento). Idempotente.
/// O 2FA fica por ativar: no primeiro login a aplicação conduz o utilizador à ativação (PLT-RF-001).
/// </summary>
public static class DemoSeeder
{
    public static readonly Guid DemoTabletId = Guid.Parse("01926000-0000-7000-8000-00000000d001");
    public static readonly Guid DemoPosId = Guid.Parse("01926000-0000-7000-8000-00000000d002");

    /// <summary>PIN de supervisor de demonstração (Direção e Financeiro) para autorizar preços abaixo do mínimo no POS.</summary>
    public const string DemoSupervisorPin = "1357";

    private static readonly (
        string User,
        string Name,
        string Role,
        int? Vessel,
        int? Emp
    )[] Users =
    [
        ("admin", "Administrador do sistema", Roles.Admin, null, null),
        ("direcao", "Ana Mendes (Direção)", Roles.Management, null, 14),
        ("gestor", "Gestor de Frota", Roles.FleetManager, null, null),
        ("mestre", "José Kiala (Mestre)", Roles.Master, 1, 1),
        ("vendedora", "Teresa Domingos (Vendas)", Roles.SalesOperator, null, 15),
        ("financeiro", "Financeiro", Roles.Finance, null, null),
        ("tesouraria", "Rita Neto (Tesouraria)", Roles.Finance, null, null),
    ];

    /// <summary>Semeia a empresa <paramref name="tenantCode"/> (por omissão HortoGest:Tenancy:DefaultTenant ou "hortomar").</summary>
    public static async Task RunAsync(
        IServiceProvider services,
        string? tenantCode = null,
        CancellationToken ct = default
    )
    {
        var code = tenantCode
            ?? services.GetRequiredService<IConfiguration>()["HortoGest:Tenancy:DefaultTenant"]
            ?? "hortomar";
        await using var scope = await services
            .GetRequiredService<TenantRunner>()
            .ScopeAsync(code, ct);
        var sp = scope.ServiceProvider;
        var tenant = sp.GetRequiredService<ITenantContext>().Tenant!;
        var members = sp.GetRequiredService<MembershipService>();
        var users = sp.GetRequiredService<TenantUserService>();
        var db = sp.GetRequiredService<HortoGestDbContext>();
        var um = sp.GetRequiredService<UserManager<AppIdentityUser>>();
        var password = sp.GetRequiredService<IConfiguration>()["HortoGest:DemoPassword"]
            is { Length: > 0 } pw
            ? pw
            : throw new InvalidOperationException(
                "Defina HortoGest:DemoPassword (dotnet user-secrets ou variável de ambiente HortoGest__DemoPassword) para criar os utilizadores de demonstração."
            );
        var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DemoSeeder");
        var hasEmployees = await db.Employee.AnyAsync(ct);

        foreach (var (user, name, role, vessel, emp) in Users)
        {
            var identity = await um.FindByNameAsync(user);
            if (identity is null)
            {
                identity = new AppIdentityUser
                {
                    Id = Guid.CreateVersion7(),
                    UserName = user,
                    Email = $"{user}@hortomar.ao",
                    EmailConfirmed = true,
                    LockoutEnabled = true,
                };
                var r = await um.CreateAsync(identity, password);
                if (!r.Succeeded)
                    throw new InvalidOperationException(
                        string.Join("; ", r.Errors.Select(e => e.Description))
                    );
            }
            await members.AddAsync(tenant.Id, identity.Id, role == Roles.Admin, ct: ct); // utilizador global associado à empresa
            if (!await db.AppUser.AnyAsync(u => u.UsrId == identity.Id, ct))
            {
                // utilizador da empresa e papel pelo dono (TenantUserService, UC-PLT-02)
                var u = await users.EnsureAsync(
                    identity.Id,
                    user,
                    name,
                    identity.Email!,
                    [],
                    null,
                    ct
                );
                if (hasEmployees && emp is not null)
                    await users.UpdateAsync(u, x => x.UsrEmpId = emp, ct);
                await users.SetRolesAsync(
                    identity.Id,
                    [
                        (
                            role,
                            vessel is not null
                            && await db.Vessel.AnyAsync(v => v.VslId == vessel, ct)
                                ? vessel
                                : null,
                            null
                        ),
                    ],
                    ct
                );
            }
        }
        // dispositivos registados (UC-PLT-03a) e aprovados (UC-PLT-03b); o estado é derivado
        var devices = sp.GetRequiredService<DeviceRegistrationService>();
        var approvals = sp.GetRequiredService<DeviceApprovalService>();
        if (
            await db.Vessel.AnyAsync(v => v.VslId == 1, ct)
            && !await db.Device.AnyAsync(d => d.DevId == DemoTabletId, ct)
        )
        {
            await devices.RegisterAsync(
                DemoTabletId,
                "Tablet Hortomar I",
                "TABLET",
                "Galaxy Tab Active5",
                null,
                null,
                ct
            );
            await devices.UpdateAsync(DemoTabletId, "Tablet Hortomar I", 1, ct);
            await approvals.DecideAsync(DemoTabletId, "APPROVED", null, "Demonstração", ct);
        }
        if (!await db.Device.AnyAsync(d => d.DevId == DemoPosId, ct))
        {
            await devices.RegisterAsync(
                DemoPosId,
                "POS Doca 1",
                "POS",
                "Sunmi V2 PRO",
                null,
                null,
                ct
            );
            await approvals.DecideAsync(DemoPosId, "APPROVED", null, "Demonstração", ct);
        }

        // FSS: PIN de supervisor (UC-PLT-14), autor das autorizações de crédito e vendas de demonstração assinadas
        var direcao = await db.AppUser.FirstAsync(u => u.UsrUsername == "direcao", ct);
        var credentials = sp.GetRequiredService<CredentialService>();
        foreach (
            var u in await db
                .AppUser.AsNoTracking()
                .Where(u => u.UsrUsername == "direcao" || u.UsrUsername == "financeiro")
                .Select(u => u.UsrId)
                .ToListAsync(ct)
        )
            if (!await credentials.HasPinAsync(u, ct))
                await credentials.SetPinAsync(u, DemoSupervisorPin, ct);
        var credit = sp.GetRequiredService<BuyerCreditService>();
        await credit.AsOwnerAsync(async () =>
            await db.UpdateEachAsync(
                db.BuyerCredit.Where(b => b.BcrAuthorizedBy == Guid.Empty),
                it_ =>
                {
                    it_.BcrAuthorizedBy = direcao.UsrId;
                },
                ct
            )
        );
        await SeedSalesAsync(sp, ct);
        await SeedExpensesAsync(sp, ct);
        log.LogInformation(
            "[{Tenant}] Utilizadores de demonstração prontos ({Users}); palavra-passe definida em HortoGest:DemoPassword.",
            tenant.Code,
            string.Join(", ", Users.Select(u => u.User))
        );
    }

    /// <summary>
    /// Demonstração multi-empresa: nas outras empresas ativas ainda sem utilizadores associa "admin" (Administrador) e
    /// "direcao" (Direção) — o mesmo utilizador global entra em várias empresas e pode trocar de empresa no backoffice.
    /// </summary>
    public static async Task LinkOtherTenantsAsync(
        IServiceProvider services,
        CancellationToken ct = default
    )
    {
        var main = services.GetRequiredService<IConfiguration>()["HortoGest:Tenancy:DefaultTenant"]
            ?? "hortomar";
        var runner = services.GetRequiredService<TenantRunner>();
        foreach (var t in await services.GetRequiredService<TenantStore>().ListAsync(true, ct))
        {
            if (t.Code == main)
                continue;
            await using var scope = runner.Scope(t);
            if (
                await scope
                    .ServiceProvider.GetRequiredService<HortoGestDbContext>()
                    .AppUser.AnyAsync(ct)
            )
                continue;
            var p = scope.ServiceProvider.GetRequiredService<MembershipService>();
            await p.AddUserAsync(
                t,
                new NewTenantUser(
                    "admin",
                    "admin@hortomar.ao",
                    "Administrador do sistema",
                    null,
                    [Roles.Admin]
                ),
                tenantAdmin: true,
                by: null,
                ct
            );
            await p.AddUserAsync(
                t,
                new NewTenantUser(
                    "direcao",
                    "direcao@hortomar.ao",
                    "Ana Mendes (Direção)",
                    null,
                    [Roles.Management]
                ),
                tenantAdmin: false,
                by: null,
                ct
            );
        }
    }

    /// <summary>Lote da última pesca concluída e algumas vendas (dinheiro, TPA, crédito) com recibo, para a demonstração do FSS.</summary>
    private static async Task SeedSalesAsync(IServiceProvider sp, CancellationToken ct)
    {
        var db = sp.GetRequiredService<HortoGestDbContext>();
        if (await db.SalesDocument.AnyAsync(ct) || !await db.Buyer.AnyAsync(ct))
            return;
        var fishing = await db
            .Fishing.AsNoTracking()
            .Include(f => f.FishingCompletion)
            .Where(f => f.StatusView!.Status == "COMPLETED")
            .OrderByDescending(f => f.FishingCompletion!.FcmActualReturnAt)
            .FirstOrDefaultAsync(ct);
        if (fishing is null)
            return;
        await sp.GetRequiredService<LandingService>().CreateFromFishingAsync(fishing.FisUid, ct);
        var lot = await db
            .Landing.AsNoTracking()
            .FirstAsync(l => l.LndFisUid == fishing.FisUid, ct);
        var seller = await db
            .AppUser.AsNoTracking()
            .FirstAsync(u => u.UsrUsername == "vendedora", ct);
        var ctx = new IssueContext(
            seller.UsrId,
            null,
            new HashSet<string> { Roles.SalesOperator },
            AllowClientTime: true
        );
        var docs = sp.GetRequiredService<DocumentIssueRouter>();
        var t0 = (fishing.FishingCompletion?.FcmActualReturnAt ?? DateTime.UtcNow).AddHours(1);
        Guid B(int n) => Guid.Parse($"01926000-0000-7000-8000-00000000b00{n}");
        var sales = new (
            Guid Uid,
            string Type,
            Guid? Buyer,
            int Product,
            decimal Qty,
            string Pay,
            string? Ref
        )[]
        {
            (Guid.CreateVersion7(), "FR", null, 1, 4, "NU", null),
            (Guid.CreateVersion7(), "FT", B(1), 1, 20, "", null),
            (Guid.CreateVersion7(), "FR", B(4), 3, 6, "CD", "TPA-000123"),
            (Guid.CreateVersion7(), "FT", B(2), 1, 12, "", null),
            (Guid.CreateVersion7(), "FR", B(5), 1, 10, "TB", "TRF-77812"),
        };
        var i = 0;
        foreach (var s in sales)
        {
            IReadOnlyList<PaymentRequest>? pays = null;
            if (s.Type == "FR" && s.Pay != "NU")
            {
                var price = (
                    await FssChecks.CurrentPriceAsync(
                        db,
                        s.Product,
                        lot.LndUid,
                        DateTime.UtcNow,
                        ct
                    )
                )!.PrcUnitPrice;
                var line = HortoGest.Domain.Fss.Invoicing.Line(
                    s.Qty,
                    SalesDocumentService.Cents(price),
                    0,
                    14m,
                    "NOR"
                );
                pays =
                [
                    new PaymentRequest(
                        s.Pay,
                        SalesDocumentService.Kz(line.NetCents + line.TaxCents),
                        s.Ref
                    ),
                ];
            }
            await docs.IssueAsync(
                new IssueRequest(
                    s.Uid,
                    s.Type,
                    [new LineRequest(s.Product, s.Qty)],
                    BuyerUid: s.Buyer,
                    LandingUid: lot.LndUid,
                    Payments: pays,
                    IssuedAt: t0.AddMinutes(10 * i++)
                ),
                ctx,
                ct
            );
        }
        await sp.GetRequiredService<ReceiptService>()
            .ReceiveAsync(
                new ReceiptRequest(
                    Guid.CreateVersion7(),
                    B(1),
                    300_000,
                    "NU",
                    IssuedAt: t0.AddHours(3)
                ),
                ctx,
                ct
            );
    }

    /// <summary>EMS: despesas das pescas concluídas (combustível, gelo, rancho) aprovadas e pagas, algumas por aprovar, sugestões e recorrentes.</summary>
    private static async Task SeedExpensesAsync(IServiceProvider sp, CancellationToken ct)
    {
        var db = sp.GetRequiredService<HortoGestDbContext>();
        if (await db.Expense.AnyAsync(ct) || !await db.CompanySupplier.AnyAsync(ct))
            return;
        var svc = sp.GetRequiredService<ExpenseService>();
        var store = sp.GetRequiredService<IFileStore>();
        async Task<Guid> User(string u) =>
            await db.AppUser.Where(x => x.UsrUsername == u).Select(x => x.UsrId).FirstAsync(ct);
        var gestor = await User("gestor");
        var fin = await User("financeiro");
        var dir = await User("direcao");
        var tes = await User("tesouraria");
        var roles = (string r) => (IReadOnlySet<string>)new HashSet<string> { r };
        int Cat(string code) =>
            db.ExpenseCategory.Where(c => c.ExcCode == code).Select(c => c.ExcId).First();
        int Sup(int cpy) =>
            db.CompanySupplier.Where(c => c.CsuCpyId == cpy).Select(c => c.CsuId).First();
        // comprovativo de demonstração (PNG 1×1) — em produção é a fotografia comprimida tirada no telemóvel
        var png = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="
        );
        async Task<Guid> Receipt(string name)
        {
            var uid = Guid.CreateVersion7();
            var key = $"receipt/demo/{uid:N}";
            await store.SaveAsync(key, png, ct);
            db.Attachment.Add(
                new Attachment
                {
                    AttUid = uid,
                    AttEntityName = "PENDING",
                    AttEntityKey = "",
                    AttCategory = "RECEIPT",
                    AttFileName = name,
                    AttMimeType = "image/png",
                    AttSizeBytes = png.Length,
                    AttSha256 = Convert.ToHexStringLower(
                        System.Security.Cryptography.SHA256.HashData(png)
                    ),
                    AttStorageKey = key,
                    AttUploadStatus = "STORED",
                }
            );
            await db.SaveChangesAsync(ct);
            return uid;
        }
        var fishings = await db
            .Fishing.AsNoTracking()
            .Include(f => f.FishingDeparture)
            .Include(f => f.FishingCompletion)
            .Where(f => f.StatusView!.Status == "COMPLETED")
            .OrderBy(f => f.FishingCompletion!.FcmActualReturnAt)
            .ToListAsync(ct);
        var approvals = sp.GetRequiredService<ApprovalService>();
        var payments = sp.GetRequiredService<ExpensePaymentService>();
        var k = 0;
        foreach (var f in fishings)
        {
            k++;
            var day = DateOnly.FromDateTime(f.FishingDeparture!.FdpActualDepartureAt.AddHours(1));
            var litres = 1800 + k * 15;
            var lines = new (
                string Cat,
                int Sup,
                string Doc,
                string Desc,
                decimal Qty,
                string? Uom,
                decimal Net
            )[]
            {
                (
                    "FUEL",
                    6,
                    $"FT CP2026/{300 + k}",
                    $"Gasóleo — pesca {f.FisCode}",
                    litres,
                    "LTR",
                    litres * 400m
                ),
                (
                    "ICE",
                    7,
                    $"VD GP/{800 + k}",
                    $"Gelo (escamas) — pesca {f.FisCode}",
                    40,
                    null,
                    40 * 2500m
                ),
                ("VICTUALS", 0, "", $"Rancho da tripulação — pesca {f.FisCode}", 1, null, 65000m),
            };
            foreach (var l in lines)
            {
                var vd = l.Doc.StartsWith("VD");
                var uid = await svc.CreateAsync(
                    new ExpenseInput(
                        Cat(l.Cat),
                        day,
                        l.Desc,
                        l.Net,
                        l.Cat == "FUEL" ? Math.Round(l.Net * 0.14m, 2) : 0,
                        FishingUid: f.FisUid,
                        SupplierId: l.Sup == 0 ? null : Sup(l.Sup),
                        SupplierDocType: l.Sup == 0 ? "NONE"
                            : vd ? "VD"
                            : "FT",
                        SupplierDocNo: l.Doc == "" ? null : l.Doc,
                        Quantity: l.Qty,
                        UomCode: l.Uom,
                        ReceiptUid: await Receipt($"{l.Cat.ToLowerInvariant()}-{f.FisCode}.png")
                    ),
                    gestor,
                    ct
                );
                var last = k == fishings.Count;
                await svc.SubmitAsync(uid, gestor, ct);
                if (last && l.Cat != "ICE")
                    continue; // a última pesca fica com despesas por aprovar
                await approvals.DecideAsync(uid, true, null, fin, roles(Roles.Finance), ct);
                if (await EmsChecks.StatusAsync(db, uid, ct) == "SUBMITTED")
                    await approvals.DecideAsync(
                        uid,
                        true,
                        "Conforme o consumo da viagem.",
                        dir,
                        roles(Roles.Management),
                        ct
                    ); // acima de 500 000 Kz: 2.º nível
                if (k <= fishings.Count - 2)
                {
                    var gross = await db
                        .Expense.Where(e => e.ExpUid == uid)
                        .Select(e => e.ExpGrossAmount)
                        .FirstAsync(ct);
                    await payments.PayAsync(
                        uid,
                        new PaymentInput(
                            gross,
                            l.Cat == "FUEL" ? "TB" : "NU",
                            l.Cat == "FUEL" ? 1 : null,
                            l.Cat == "FUEL" ? $"TRF-{9000 + k}" : null,
                            DateTime.UtcNow.AddDays(-(fishings.Count - k) * 5)
                        ),
                        tes,
                        ct
                    );
                }
            }
        }
        var auto = sp.GetRequiredService<ExpenseAutomation>();
        await auto.SweepAsync(ct); // manutenções concluídas e licença com taxa → rascunhos
        await sp.GetRequiredService<RecurringExpenseService>()
            .GenerateDueAsync(ExpenseService.Today(), ct);
    }
}
