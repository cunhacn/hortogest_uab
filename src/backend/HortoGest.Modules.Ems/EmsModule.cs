/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Ownership;
using HortoGest.Infrastructure.Rules;
using HortoGest.Modules.Ems.Endpoints;
using HortoGest.Modules.Ems.Events;
using HortoGest.Modules.Ems.Jobs;
using HortoGest.Modules.Ems.Rules;
using HortoGest.Modules.Ems.Services;
using HortoGest.Platform;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace HortoGest.Modules.Ems;

/// <summary>Módulo EMS — Expenses Management System (R3).</summary>
public static class EmsModule
{
    public static IServiceCollection AddEms(this IServiceCollection services)
    {
        // serviços donos (um por classe da matriz CRUD/AD do EMS, ADR-052 / ADR-EMS-01/02)
        services.AddOwnedServices(typeof(EmsModule).Assembly);
        services.AddScoped<ExpenseService>();
        services.AddScoped<ApprovalService>();
        services.AddScoped<ExpensePaymentService>();
        services.AddScoped<SupplierService>();
        services.AddScoped<ExpenseCategoryService>();
        services.AddScoped<CostCenterService>();
        services.AddScoped<ApprovalRuleService>();
        services.AddScoped<RecurringExpenseService>();
        services.AddScoped<IrtTableService>();
        services.AddScoped<PayrollService>();
        services.AddScoped<AdvanceService>();
        services.AddScoped<ProfitService>();
        services.AddScoped<SupplierInvoiceCheckService>();
        services.AddScoped<ExpenseAutomation>();
        services.AddScoped<EmsJobs>();
        foreach (
            var r in new IEntityRule[]
            {
                new ExpenseRules(),
                new ExpenseApprovalRules(),
                new ExpensePaymentRules(),
                new CostCenterRules(),
                new CompanySupplierRules(),
                new BankAccountRules(),
                new ApprovalRuleRules(),
                new RecurringExpenseRules(),
                new EmployeeAdvanceRules(),
                new IrtBracketRules(),
                new PayrollRunRules(),
                new ProfitDistributionRules(),
            }
        )
            services.AddSingleton(r);
        // eventos do FPS que geram despesas em rascunho (EMSR-010, FPS-RF-007, barcos de apoio)
        foreach (
            var t in new[]
            {
                "fps.vessel.event-recorded.v1",
                "fps.vessel.event-completed.v1",
                "fps.vessel.certificate-recorded.v1",
                "fps.fishing.completed.v1",
            }
        )
            services.AddScoped<IIntegrationEventHandler>(sp => new SuggestExpensesHandler(
                t,
                sp.GetRequiredService<ExpenseAutomation>()
            ));
        // EMS-RF-005: centro de custo de cada embarcação nova
        services.AddScoped<IIntegrationEventHandler, VesselCreatedHandler>();
        return services;
    }

    public static void MapEms(this IEndpointRouteBuilder app) => app.MapEmsEndpoints();
}
