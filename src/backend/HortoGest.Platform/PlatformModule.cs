/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Identity;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Infrastructure.Persistence;
using HortoGest.Infrastructure.Rules;
using HortoGest.Infrastructure.Tenancy;
using HortoGest.Infrastructure.Tenancy.Provisioning;
using HortoGest.Infrastructure.Users;
using HortoGest.Platform.Admin;
using HortoGest.Platform.Auth;
using HortoGest.Platform.Data;
using HortoGest.Platform.Security;
using HortoGest.Platform.Sync;
using HortoGest.Platform.Tenancy;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HortoGest.Platform;

/// <summary>Registo da plataforma transversal (PLT): persistência, identidade, autorização, auditoria, sincronização.</summary>
public static class PlatformModule
{
    public static IServiceCollection AddPlatform(
        this IServiceCollection services,
        IConfiguration config,
        bool web = true
    )
    {
        // Multi-empresa (ADR-019): catálogo (empresas, utilizadores globais/Identity, associações) + uma base por empresa
        services.AddTenantCatalog(config);
        services.AddScoped<ITenantContext, TenantContext>();
        services.AddSingleton<TenantRunner>();
        services.AddScoped<AuditInterceptor>();
        // regras de negócio transversais (ADR-041): feed de sincronização, formatos das colunas e regras da plataforma
        services.AddSingleton<IEntityRule, Rules.ChangeFeedRule>();
        services.AddSingleton<IEntityRule, Rules.ColumnFormatRule>();
        foreach (
            var r in new IEntityRule[]
            {
                new Rules.AttachmentRules(),
                new Rules.SystemParameterRules(),
                new Rules.AppUserRules(),
                new Rules.UserRoleRules(),
                new Rules.DeviceRules(),
                new Rules.AuditLogRules(),
                new Rules.CompanyRules(),
            }
        )
            services.AddSingleton(r);
        services.AddSingleton<BusinessRulesInterceptor>();
        services.AddSingleton<TenantDbFactory>();
        // propriedade das classes (ADR-052): o OwnershipInterceptor corre depois das regras e da auditoria
        services.AddOwnedServices(typeof(PlatformModule).Assembly);
        services.AddDbContext<HortoGestDbContext>(
            (sp, o) =>
                o.UseTarget(sp.GetRequiredService<ITenantContext>().Database)
                    .AddInterceptors(
                        sp.GetRequiredService<BusinessRulesInterceptor>(),
                        sp.GetRequiredService<AuditInterceptor>(),
                        sp.GetRequiredService<OwnershipInterceptor>()
                    )
        );
        // serviços donos da plataforma (um por classe da matriz CRUD/AD)
        services.AddScoped<TenantUserService>();
        services.AddScoped<Security.CredentialService>();
        services.AddScoped<Devices.DeviceRegistrationService>();
        services.AddScoped<Devices.DeviceApprovalService>();
        services.AddScoped<Admin.SystemParameterService>();
        services.AddScoped<Admin.ReferenceDataService>();
        services.AddScoped<Admin.BackupService>();
        services.AddScoped<SystemParameters>();
        services.AddSingleton<TableCatalog>();
        services.AddScoped<GenericRows>();
        services.AddSingleton(sp =>
        {
            var r = new SyncRegistry();
            foreach (var c in sp.GetServices<IConfigureSyncRegistry>())
                c.Configure(r);
            return r;
        });
        services.AddScoped<SyncService>();
        services.AddSingleton<OutboxDispatcher>();
        services.AddScoped<Files.IFileStore, Files.LocalFileStore>();

        if (!web)
        {
            // o Worker não aprovisiona empresas nem tem o Identity (UserManager): sem o provisionador, a validação do contentor passa
            Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.RemoveAll<TenantProvisioner>(
                services
            );
            Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.RemoveAll<MembershipService>(
                services
            );
            services.AddScoped<IRequestContext, SystemRequestContext>();
            return services;
        }

        services.AddHttpContextAccessor();
        services.AddScoped<IRequestContext, HttpRequestContext>();
        var offlineHours = config.GetValue("HortoGest:OfflineSessionHours", 72);
        services
            .AddIdentityApiEndpoints<AppIdentityUser>(o =>
            {
                o.Password.RequiredLength = 10;
                o.Password.RequireNonAlphanumeric = false;
                o.Lockout.MaxFailedAccessAttempts = 5; // PLT-RF-001
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                o.User.RequireUniqueEmail = true;
                o.SignIn.RequireConfirmedAccount = false;
            })
            .AddEntityFrameworkStores<AppIdentityDbContext>()
            .AddClaimsPrincipalFactory<TenantClaimsPrincipalFactory>();
        // a renovação periódica do cookie (security stamp) mantém a empresa da sessão
        services.Configure<SecurityStampValidatorOptions>(o =>
            o.OnRefreshingPrincipal = c =>
            {
                if (
                    c.CurrentPrincipal?.FindFirst(Claims.Tenant) is { } t
                    && c.NewPrincipal?.Identity is System.Security.Claims.ClaimsIdentity ni
                    && !ni.HasClaim(x => x.Type == Claims.Tenant)
                )
                    ni.AddClaim(new System.Security.Claims.Claim(Claims.Tenant, t.Value));
                return Task.CompletedTask;
            }
        );
        services.Configure<Microsoft.AspNetCore.Authentication.BearerToken.BearerTokenOptions>(
            IdentityConstants.BearerScheme,
            o =>
            {
                o.BearerTokenExpiration = TimeSpan.FromHours(1);
                o.RefreshTokenExpiration = TimeSpan.FromHours(offlineHours); // PLTR-002: sessão offline máxima
            }
        );
        services.ConfigureApplicationCookie(o =>
        {
            o.Cookie.Name = "hortogest.auth";
            o.Cookie.HttpOnly = true;
            o.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Strict;
            o.Cookie.SecurePolicy = Microsoft.AspNetCore.Http.CookieSecurePolicy.SameAsRequest;
            o.ExpireTimeSpan = TimeSpan.FromHours(10);
            o.SlidingExpiration = true;
        });
        services.AddScoped<IClaimsTransformation, HortoGestClaimsTransformation>();
        services.AddAuthorization(Policies.Configure);
        return services;
    }

    public static void MapPlatform(this IEndpointRouteBuilder app)
    {
        Tenancy.TenantEndpoints.MapTenantInfo(app);
        app.MapAuth();
        app.MapAdmin();
        app.MapSync();
        Files.AttachmentEndpoints.MapAttachments(app);
    }
}
