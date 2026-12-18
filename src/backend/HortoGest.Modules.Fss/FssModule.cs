/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Infrastructure.Rules;
using HortoGest.Modules.Fss.Agt;
using HortoGest.Modules.Fss.Endpoints;
using HortoGest.Modules.Fss.Events;
using HortoGest.Modules.Fss.Jobs;
using HortoGest.Modules.Fss.Rules;
using HortoGest.Modules.Fss.Services;
using HortoGest.Modules.Fss.Signing;
using HortoGest.Modules.Fss.Sync;
using HortoGest.Platform;
using HortoGest.Platform.Sync;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HortoGest.Modules.Fss;

/// <summary>Módulo FSS — Fish Sales System (R2).</summary>
public static class FssModule
{
    public const string Pos = "POS";

    public static IServiceCollection AddFss(this IServiceCollection services, IConfiguration config)
    {
        // serviços donos (um por classe da matriz CRUD/AD, ADR-052 / ADR-FSS-01/02)
        services.AddOwnedServices(typeof(FssModule).Assembly);
        services.AddScoped<BuyerService>();
        services.AddScoped<BuyerCreditService>();
        services.AddScoped<ProductService>();
        services.AddScoped<CashSessionService>();
        services.AddScoped<LandingService>();
        services.AddScoped<LotClosureService>();
        services.AddScoped<LotReconciliationService>();
        services.AddScoped<CashInvoiceService>();
        services.AddScoped<CreditInvoiceService>();
        services.AddScoped<ReceiptService>();
        services.AddScoped<AdjustmentNoteService>();
        services.AddScoped<DocumentIssueRouter>();
        services.AddScoped<CertificationService>();
        services.AddScoped<DocumentCancellationService>();
        services.AddScoped<PrintService>();
        services.AddScoped<SeriesService>();
        services.AddScoped<AgtService>();
        services.AddScoped<SaftExporter>();
        services.AddScoped<FssJobs>();
        foreach (
            var r in new IEntityRule[]
            {
                new SalesDocumentRules(),
                new SalesDocumentLineRules(),
                new PaymentRules(),
                new PaymentAllocationRules(),
                new BuyerRules(),
                new ProductPriceRules(),
                new CashMovementRules(),
                new CashSessionRules(),
                new LandingRules(),
                new LandingItemRules(),
                new LotClosureRules(),
                new LotClosureItemRules(),
                new LotReconciliationRules(),
                new BuyerCreditRules(),
                new DocumentCertificationRules(),
                new DocumentCancellationRules(),
            }
        )
            services.AddSingleton(r);
        services.AddSingleton<FileSigningKeyProvider.KeyCache>();
        services.AddScoped<ISigningKeyProvider, FileSigningKeyProvider>(); // por empresa (ADR-023)
        // AGT: simulador em desenvolvimento/testes; HML/PRD por HTTPS (URL em plt.EXTERNAL_API_CONFIG ou configuração)
        var mode = config["HortoGest:Agt:Mode"] ?? "SIMULATOR";
        if (mode == "SIMULATOR")
            services.AddSingleton<IAgtClient, SimulatorAgtClient>();
        else
            services
                .AddHttpClient<IAgtClient, HttpAgtClient>(c =>
                {
                    c.BaseAddress = new Uri(
                        (
                            config["HortoGest:Agt:BaseUrl"] is { Length: > 0 } bu
                                ? bu
                                : (
                                    mode == "PRD"
                                        ? "https://sifp.minfin.gov.ao/sigt/fe/v1"
                                        : "https://sifphml.minfin.gov.ao/sigt/fe/v1"
                                )
                        ).TrimEnd('/') + "/"
                    );
                    c.Timeout = TimeSpan.FromSeconds(30);
                })
                .AddTypedClient<IAgtClient>((http, _) => new HttpAgtClient(http, mode));
        services.AddSingleton<IConfigureSyncRegistry, FssSyncPolicies>();
        services.AddScoped<ISyncReferenceProvider, PosReference>();
        services.AddScoped<ISyncCommandHandler, PosDocumentHandler>();
        services.AddScoped<ISyncCommandHandler, PosReceiptHandler>();
        services.AddScoped<ISyncMutationValidator, PosCashValidator>();
        services.AddScoped<ISyncRowDecorator, SalesDocumentRowDecorator>();
        services.AddScoped<ISyncRowDecorator, CashSessionRowDecorator>();
        services.AddScoped<IIntegrationEventHandler, FishingCompletedHandler>();
        services.AddScoped<IIntegrationEventHandler, DeviceBlockedHandler>();
        return services;
    }

    public static void MapFss(this IEndpointRouteBuilder app) => app.MapFssEndpoints();

    public static async Task<IReadOnlySet<string>> RolesOfAsync(
        HortoGestDbContext db,
        Guid user,
        CancellationToken ct
    ) =>
        (
            await db
                .UserRole.AsNoTracking()
                .Where(r =>
                    r.UrsUsrId == user
                    && (
                        r.UrsValidTo == null
                        || r.UrsValidTo >= DateOnly.FromDateTime(DateTime.UtcNow)
                    )
                )
                .Select(r => r.UrsRolCode)
                .ToListAsync(ct)
        ).ToHashSet();
}
