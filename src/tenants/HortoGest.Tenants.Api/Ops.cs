/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Security.Claims;
using System.Text.Encodings.Web;
using HortoGest.Infrastructure.Identity;
using HortoGest.Infrastructure.Tenancy;
using HortoGest.Infrastructure.Tenancy.Catalog;
using HortoGest.Infrastructure.Tenancy.Provisioning;
using HortoGest.Tenants.Api.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Tenants.Api;

public static class Ops
{
    public const string OpRole = "hg:op",
        Mfa = "hg:mfa";
    public const string Read = "ops.read",
        Write = "ops.write",
        Owner = "ops.owner";

    public static void Policies(AuthorizationOptions o)
    {
        AuthorizationPolicyBuilder Base() =>
            new AuthorizationPolicyBuilder().RequireAuthenticatedUser().RequireClaim(Mfa, "true");
        o.AddPolicy(Read, Base().RequireClaim(OpRole, "OWNER", "OPERATOR", "SUPPORT").Build());
        o.AddPolicy(Write, Base().RequireClaim(OpRole, "OWNER", "OPERATOR").Build());
        o.AddPolicy(Owner, Base().RequireClaim(OpRole, "OWNER").Build());
    }

    private static Guid? Uid(this ClaimsPrincipal p) =>
        Guid.TryParse(p.FindFirstValue(ClaimTypes.NameIdentifier), out var g) ? g : null;

    private static IResult Rule(string rule, string message, int status = 422) =>
        Results.Problem(
            new ProblemDetails
            {
                Status = status,
                Title = message,
                Type = "https://hortogest.ao/problems/rule-violation",
                Extensions = { ["violations"] = new[] { new { ruleId = rule, message } } },
            }
        );

    /// <summary>Converte as exceções de aprovisionamento em Problem Details.</summary>
    private sealed class Errors : IEndpointFilter
    {
        public async ValueTask<object?> InvokeAsync(
            EndpointFilterInvocationContext c,
            EndpointFilterDelegate next
        )
        {
            try
            {
                return await next(c);
            }
            catch (ProvisioningException ex)
            {
                return Rule(ex.Rule, ex.Message[(ex.Rule.Length + 2)..]);
            }
        }
    }

    public static void MapOps(this IEndpointRouteBuilder app)
    {
        // ------------------------------------------------------------------ autenticação dos operadores
        var auth = app.MapGroup("/ops/auth").WithTags("Autenticação (operadores)");
        auth.MapPost(
                "/login",
                async (
                    OpsLogin req,
                    SignInManager<AppIdentityUser> signIn,
                    UserManager<AppIdentityUser> users,
                    IDbContextFactory<CatalogDbContext> catalog
                ) =>
                {
                    var user = await users.FindByNameAsync(req.Username);
                    await using var db = await catalog.CreateDbContextAsync();
                    if (
                        user is null
                        || !await db.PlatformOperator.AnyAsync(o =>
                            o.PloUsrId == user.Id && o.PloIsActive
                        )
                    )
                    {
                        db.TenantEvent.Add(
                            new TenantEvent
                            {
                                TneAction = "OPS_LOGIN_DENIED",
                                TneUsrId = user?.Id,
                                TneDetails = System.Text.Json.JsonSerializer.Serialize(
                                    new { req.Username }
                                ),
                            }
                        );
                        await db.SaveChangesAsync();
                        return Results.Problem(
                            statusCode: 401,
                            title: "Utilizador, palavra-passe ou código inválidos.",
                            detail: "Failed"
                        );
                    }
                    var r = await signIn.PasswordSignInAsync(
                        req.Username,
                        req.Password,
                        false,
                        lockoutOnFailure: true
                    );
                    if (r.RequiresTwoFactor && !string.IsNullOrWhiteSpace(req.TwoFactorCode))
                        r = await signIn.TwoFactorAuthenticatorSignInAsync(
                            req.TwoFactorCode.Replace(" ", ""),
                            false,
                            false
                        );
                    db.TenantEvent.Add(
                        new TenantEvent
                        {
                            TneAction = r.Succeeded ? "OPS_LOGIN" : "OPS_LOGIN_FAILED",
                            TneUsrId = user.Id,
                        }
                    );
                    await db.SaveChangesAsync();
                    if (r.Succeeded)
                        return Results.NoContent();
                    var detail =
                        r.IsLockedOut ? "LockedOut"
                        : r.RequiresTwoFactor ? "RequiresTwoFactor"
                        : "Failed";
                    return Results.Problem(
                        statusCode: 401,
                        detail: detail,
                        title: detail switch
                        {
                            "LockedOut" =>
                                "Conta temporariamente bloqueada após várias tentativas falhadas.",
                            "RequiresTwoFactor" => "Introduza o código de verificação (2.º fator).",
                            _ => "Utilizador, palavra-passe ou código inválidos.",
                        }
                    );
                }
            )
            .AllowAnonymous();
        auth.MapPost("/logout", async (SignInManager<AppIdentityUser> s) =>
        {
            await s.SignOutAsync();
            return Results.NoContent();
        });
        auth.MapGet("/me", (ClaimsPrincipal p) =>
                p.Identity?.IsAuthenticated == true && p.FindFirstValue(OpRole) is { } role
                    ? Results.Ok(
                        new
                        {
                            id = p.Uid(),
                            username = p.Identity.Name,
                            role,
                            twoFactorEnabled = p.HasClaim(Mfa, "true"),
                        }
                    )
                    : Results.Unauthorized()
            )
            .AllowAnonymous();
        auth.MapGet(
                "/2fa",
                async (ClaimsPrincipal p, UserManager<AppIdentityUser> users, UrlEncoder enc) =>
                {
                    var u = await users.GetUserAsync(p);
                    if (u is null)
                        return Results.Unauthorized();
                    if (u.TwoFactorEnabled)
                        return Results.Ok(new { isEnabled = true });
                    var key = await users.GetAuthenticatorKeyAsync(u);
                    if (string.IsNullOrEmpty(key))
                    {
                        await users.ResetAuthenticatorKeyAsync(u);
                        key = await users.GetAuthenticatorKeyAsync(u);
                    }
                    return Results.Ok(
                        new
                        {
                            isEnabled = false,
                            sharedKey = key,
                            authenticatorUri = $"otpauth://totp/{enc.Encode("HortoGest Empresas")}:{enc.Encode(u.UserName!)}?secret={key}&issuer={enc.Encode("HortoGest Empresas")}&digits=6",
                        }
                    );
                }
            )
            .RequireAuthorization();
        auth.MapPost(
                "/2fa/enable",
                async (
                    OpsCode req,
                    ClaimsPrincipal p,
                    UserManager<AppIdentityUser> users,
                    SignInManager<AppIdentityUser> signIn
                ) =>
                {
                    var u = await users.GetUserAsync(p);
                    if (u is null)
                        return Results.Unauthorized();
                    if (
                        !await users.VerifyTwoFactorTokenAsync(
                            u,
                            users.Options.Tokens.AuthenticatorTokenProvider,
                            req.Code.Replace(" ", "")
                        )
                    )
                        return Rule("PLT-RF-001", "Código de verificação inválido.");
                    await users.SetTwoFactorEnabledAsync(u, true);
                    var codes = await users.GenerateNewTwoFactorRecoveryCodesAsync(u, 10);
                    await signIn.RefreshSignInAsync(u);
                    return Results.Ok(new { recoveryCodes = codes });
                }
            )
            .RequireAuthorization();

        // ------------------------------------------------------------------ empresas
        var g = app.MapGroup("/ops/api")
            .WithTags("Empresas")
            .AddEndpointFilter<Errors>()
            .RequireAuthorization(Read);

        g.MapGet("/tenants", async (IDbContextFactory<CatalogDbContext> catalog) =>
        {
            await using var db = await catalog.CreateDbContextAsync();
            return Results.Ok(
                await db
                    .Tenant.AsNoTracking()
                    .OrderBy(t => t.TntName)
                    .Select(t => new
                    {
                        // estado derivado (cat_vw_tenant_status) e imagem da empresa (COMPANY_BRANDING), ADR-CAT-01
                        id = t.TntId,
                        code = t.TntCode,
                        name = t.TntName,
                        nif = t.TntNif,
                        subdomain = t.TntSubdomain,
                        dbName = t.TntDbName,
                        status = t.StatusView!.Status,
                        statusReason = t.StatusView.StatusReason,
                        primaryColor = t.Branding != null ? t.Branding.TbrPrimaryColor : null,
                        hasLogo = t.Branding != null && t.Branding.TbrLogoMime != null,
                        logoVersion = t.Branding != null ? t.Branding.TbrLogoUpdatedAt : null,
                        createdAt = t.TntCreatedAt,
                        provisionedAt = t.TntProvisionedAt,
                        users = t.Members.Count(m => m.TnmStatus == "ACTIVE"),
                        admins = t.Members.Count(m =>
                            m.TnmStatus == "ACTIVE" && m.TnmIsTenantAdmin
                        ),
                        lastAccessAt = t.Members.Max(m => m.TnmLastAccessAt),
                    })
                    .ToListAsync()
            );
        });

        g.MapPost(
                "/tenants",
                async (CreateTenantRequest req, TenantProvisioner p, ClaimsPrincipal me) =>
                {
                    var t = await p.CreateAsync(
                        new NewTenant(
                            req.Code,
                            req.Name,
                            req.LegalName,
                            req.Nif,
                            req.Subdomain,
                            null,
                            req.PrimaryColor,
                            null,
                            new NewTenantUser(
                                req.AdminUsername,
                                req.AdminEmail,
                                req.AdminDisplayName,
                                req.AdminPassword
                            ),
                            req.ServerVersion
                        ),
                        me.Uid()
                    );
                    return Results.Created(
                        $"/ops/api/tenants/{t.Id}",
                        new
                        {
                            id = t.Id,
                            code = t.Code,
                            dbName = t.DbName,
                            status = t.Status,
                        }
                    );
                }
            )
            .RequireAuthorization(Write);

        g.MapGet(
            "/tenants/{id:int}",
            async (
                int id,
                IDbContextFactory<CatalogDbContext> catalog,
                UserManager<AppIdentityUser> users
            ) =>
            {
                await using var db = await catalog.CreateDbContextAsync();
                var t = await db
                    .Tenant.AsNoTracking()
                    .Include(x => x.Branding)
                    .Include(x => x.StatusView)
                    .FirstOrDefaultAsync(x => x.TntId == id);
                if (t is null)
                    return Results.NotFound();
                var members = await db
                    .TenantMembership.AsNoTracking()
                    .Where(m => m.TnmTntId == id)
                    .ToListAsync();
                var ids = members.Select(m => m.TnmUsrId).ToList();
                var idents = await users
                    .Users.AsNoTracking()
                    .Where(u => ids.Contains(u.Id))
                    .ToDictionaryAsync(u => u.Id);
                var shared = await db
                    .TenantMembership.AsNoTracking()
                    .Where(m => ids.Contains(m.TnmUsrId))
                    .GroupBy(m => m.TnmUsrId)
                    .Select(x => new { x.Key, n = x.Count() })
                    .ToDictionaryAsync(x => x.Key, x => x.n);
                var migrations = await db
                    .TenantMigration.AsNoTracking()
                    .Where(m => m.TmgTntId == id)
                    .OrderBy(m => m.TmgName)
                    .Select(m => new { name = m.TmgName, appliedAt = m.TmgAppliedAt })
                    .ToListAsync();
                var events = await db
                    .TenantEvent.AsNoTracking()
                    .Where(e => e.TneTntId == id)
                    .OrderByDescending(e => e.TneId)
                    .Take(50)
                    .Select(e => new
                    {
                        at = e.TneOccurredAt,
                        action = e.TneAction,
                        userId = e.TneUsrId,
                        details = e.TneDetails,
                    })
                    .ToListAsync();
                return Results.Ok(
                    new
                    {
                        id = t.TntId,
                        code = t.TntCode,
                        name = t.TntName,
                        legalName = t.TntLegalName,
                        nif = t.TntNif,
                        subdomain = t.TntSubdomain,
                        dbName = t.TntDbName,
                        dbServerVersion = t.TntDbServerVersion,
                        status = t.StatusView!.Status,
                        statusReason = t.StatusView.StatusReason,
                        primaryColor = t.Branding?.TbrPrimaryColor,
                        hasLogo = t.Branding?.TbrLogoMime != null,
                        logoVersion = t.Branding?.TbrLogoUpdatedAt?.Ticks,
                        createdAt = t.TntCreatedAt,
                        provisionedAt = t.TntProvisionedAt,
                        migrations,
                        events,
                        members = members
                            .OrderBy(m => idents.GetValueOrDefault(m.TnmUsrId)?.UserName)
                            .Select(m => new
                            {
                                userId = m.TnmUsrId,
                                username = idents.GetValueOrDefault(m.TnmUsrId)?.UserName,
                                email = idents.GetValueOrDefault(m.TnmUsrId)?.Email,
                                twoFactorEnabled = idents
                                    .GetValueOrDefault(m.TnmUsrId)
                                    ?.TwoFactorEnabled
                                    ?? false,
                                isAdmin = m.TnmIsTenantAdmin,
                                status = m.TnmStatus,
                                lastAccessAt = m.TnmLastAccessAt,
                                companies = shared.GetValueOrDefault(m.TnmUsrId),
                            }),
                    }
                );
            }
        );

        g.MapPut(
                "/tenants/{id:int}",
                async (
                    int id,
                    UpdateTenantRequest req,
                    TenantProvisioner p,
                    TenantBrandingService branding,
                    ClaimsPrincipal me
                ) =>
                {
                    // dados da empresa (UC-CAT-02) e cor da imagem (UC-CAT-04)
                    await p.UpdateAsync(
                        id,
                        req.Name,
                        req.LegalName,
                        req.Nif,
                        req.Subdomain,
                        me.Uid()
                    );
                    await branding.SetColorAsync(id, req.PrimaryColor, me.Uid());
                    return Results.NoContent();
                }
            )
            .RequireAuthorization(Write);

        g.MapPost(
                "/tenants/{id:int}/suspend",
                async (int id, ReasonRequest req, TenantSuspensionService p, ClaimsPrincipal me) =>
                {
                    await p.SetStatusAsync(id, false, req.Reason, me.Uid());
                    return Results.NoContent();
                }
            )
            .RequireAuthorization(Write);
        g.MapPost(
                "/tenants/{id:int}/resume",
                async (int id, TenantSuspensionService p, ClaimsPrincipal me) =>
                {
                    await p.SetStatusAsync(id, true, null, me.Uid());
                    return Results.NoContent();
                }
            )
            .RequireAuthorization(Write);

        // logótipo (PLT-RF-014): ficheiro em multipart/form-data, campo "file"
        g.MapPut(
                "/tenants/{id:int}/logo",
                async (int id, IFormFile file, TenantBrandingService p, ClaimsPrincipal me) =>
                {
                    if (file.Length > TenantBrandingService.MaxLogoBytes)
                        return Rule("CATR-006", "O logótipo tem de ter até 512 KB.");
                    using var ms = new MemoryStream();
                    await file.CopyToAsync(ms);
                    await p.SetLogoAsync(id, ms.ToArray(), me.Uid());
                    return Results.NoContent();
                }
            )
            .RequireAuthorization(Write)
            .DisableAntiforgery();
        g.MapDelete(
                "/tenants/{id:int}/logo",
                async (int id, TenantBrandingService p, ClaimsPrincipal me) =>
                {
                    await p.SetLogoAsync(id, null, me.Uid());
                    return Results.NoContent();
                }
            )
            .RequireAuthorization(Write);
        g.MapGet(
            "/tenants/{id:int}/logo",
            async (int id, IDbContextFactory<CatalogDbContext> catalog) =>
            {
                await using var db = await catalog.CreateDbContextAsync();
                var l = await db
                    .CompanyBranding.AsNoTracking()
                    .Where(b => b.TbrTntId == id && b.TbrLogo != null)
                    .Select(b => new { b.TbrLogo, b.TbrLogoMime })
                    .FirstOrDefaultAsync();
                return l is null ? Results.NotFound() : Results.File(l.TbrLogo!, l.TbrLogoMime!);
            }
        );

        // utilizadores da empresa (administradores e outros): criados no catálogo ou associados se já existirem
        g.MapPost(
                "/tenants/{id:int}/users",
                async (
                    int id,
                    AddUserRequest req,
                    MembershipService p,
                    TenantStore store,
                    IDbContextFactory<CatalogDbContext> catalog,
                    ClaimsPrincipal me
                ) =>
                {
                    await using var db = await catalog.CreateDbContextAsync();
                    var t = await db
                        .Tenant.AsNoTracking()
                        .Include(x => x.Branding)
                        .Include(x => x.StatusView)
                        .FirstOrDefaultAsync(x => x.TntId == id);
                    if (t is null)
                        return Results.NotFound();
                    if (t.StatusView?.Status is not (TenantStatus.Active or TenantStatus.Suspended))
                        return Rule("CATR-005", "A empresa não está aprovisionada.");
                    var roles = req.Admin
                        ? new[] { "ADMIN" }.Concat(req.Roles ?? []).Distinct().ToArray()
                        : req.Roles ?? [];
                    if (roles.Length == 0)
                        return Rule("CATR-002", "Indique pelo menos um papel.");
                    var uid = await p.AddUserAsync(
                        TenantInfo.From(t, t.StatusView!.Status),
                        new NewTenantUser(
                            req.Username.Trim(),
                            req.Email.Trim(),
                            req.DisplayName.Trim(),
                            req.Password,
                            roles
                        ),
                        req.Admin,
                        me.Uid()
                    );
                    return Results.Ok(new { userId = uid });
                }
            )
            .RequireAuthorization(Write);

        g.MapPost(
                "/tenants/{id:int}/users/{uid:guid}/suspend",
                (int id, Guid uid, MembershipService m, ClaimsPrincipal me) =>
                    Membership(id, uid, false, m, me)
            )
            .RequireAuthorization(Write);
        g.MapPost(
                "/tenants/{id:int}/users/{uid:guid}/resume",
                (int id, Guid uid, MembershipService m, ClaimsPrincipal me) =>
                    Membership(id, uid, true, m, me)
            )
            .RequireAuthorization(Write);

        // credenciais globais (afetam todas as empresas do utilizador)
        g.MapPost(
                "/users/{uid:guid}/reset-password",
                async (Guid uid, PasswordRequest req, UserManager<AppIdentityUser> users) =>
                {
                    var u = await users.FindByIdAsync(uid.ToString());
                    if (u is null)
                        return Results.NotFound();
                    var r = await users.ResetPasswordAsync(
                        u,
                        await users.GeneratePasswordResetTokenAsync(u),
                        req.Password
                    );
                    if (!r.Succeeded)
                        return Rule(
                            "PASSWORD",
                            string.Join(" ", r.Errors.Select(e => e.Description))
                        );
                    await users.SetLockoutEndDateAsync(u, null);
                    return Results.NoContent();
                }
            )
            .RequireAuthorization(Write);
        g.MapPost(
                "/users/{uid:guid}/reset-2fa",
                async (Guid uid, UserManager<AppIdentityUser> users) =>
                {
                    var u = await users.FindByIdAsync(uid.ToString());
                    if (u is null)
                        return Results.NotFound();
                    await users.SetTwoFactorEnabledAsync(u, false);
                    await users.ResetAuthenticatorKeyAsync(u);
                    await users.UpdateSecurityStampAsync(u);
                    return Results.NoContent();
                }
            )
            .RequireAuthorization(Write);

        // migrações db/migrations aplicadas empresa a empresa
        g.MapPost("/migrations/apply", async (TenantMigrationService p, ClaimsPrincipal me) =>
                Results.Ok(await p.MigrateAllAsync(me.Uid()))
            )
            .RequireAuthorization(Owner);

        g.MapGet("/events", async (IDbContextFactory<CatalogDbContext> catalog) =>
        {
            await using var db = await catalog.CreateDbContextAsync();
            return Results.Ok(
                await db
                    .TenantEvent.AsNoTracking()
                    .OrderByDescending(e => e.TneId)
                    .Take(100)
                    .Select(e => new
                    {
                        at = e.TneOccurredAt,
                        tenantId = e.TneTntId,
                        action = e.TneAction,
                        userId = e.TneUsrId,
                        details = e.TneDetails,
                    })
                    .ToListAsync()
            );
        });

        // operadores
        g.MapGet(
                "/operators",
                async (
                    IDbContextFactory<CatalogDbContext> catalog,
                    UserManager<AppIdentityUser> users
                ) =>
                {
                    await using var db = await catalog.CreateDbContextAsync();
                    var ops = await db.PlatformOperator.AsNoTracking().ToListAsync();
                    var ids = ops.Select(o => o.PloUsrId).ToList();
                    var names = await users
                        .Users.AsNoTracking()
                        .Where(u => ids.Contains(u.Id))
                        .ToDictionaryAsync(
                            u => u.Id,
                            u => new
                            {
                                u.UserName,
                                u.Email,
                                u.TwoFactorEnabled,
                            }
                        );
                    return Results.Ok(
                        ops.Select(o => new
                        {
                            userId = o.PloUsrId,
                            role = o.PloRole,
                            isActive = o.PloIsActive,
                            username = names.GetValueOrDefault(o.PloUsrId)?.UserName,
                            email = names.GetValueOrDefault(o.PloUsrId)?.Email,
                            twoFactorEnabled = names.GetValueOrDefault(o.PloUsrId)?.TwoFactorEnabled
                                ?? false,
                        })
                    );
                }
            )
            .RequireAuthorization(Owner);
        g.MapPost("/operators", async (OperatorRequest req, IServiceProvider sp) =>
            {
                if (req.Role is not ("OWNER" or "OPERATOR" or "SUPPORT"))
                    return Rule("CATR-007", "Papel inválido.");
                var msg = await CreateOperatorAsync(
                    sp,
                    req.Username,
                    req.Email,
                    req.Password,
                    req.Role
                );
                return Results.Ok(new { message = msg });
            })
            .RequireAuthorization(Owner);
    }

    private static async Task<IResult> Membership(
        int id,
        Guid uid,
        bool active,
        MembershipService m,
        ClaimsPrincipal me
    )
    {
        await m.SetStatusAsync(id, uid, active, me.Uid());
        return Results.NoContent();
    }

    /// <summary>Cria (ou promove) um operador da plataforma. Idempotente.</summary>
    public static async Task<string> CreateOperatorAsync(
        IServiceProvider services,
        string username,
        string email,
        string? password,
        string role
    )
    {
        await using var scope = services.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var users = sp.GetRequiredService<UserManager<AppIdentityUser>>();
        var u = await users.FindByNameAsync(username);
        if (u is null)
        {
            if (string.IsNullOrEmpty(password))
                throw new ProvisioningException(
                    "CATR-007",
                    "Operador novo: indique a palavra-passe."
                );
            u = new AppIdentityUser
            {
                Id = Guid.CreateVersion7(),
                UserName = username,
                Email = email,
                EmailConfirmed = true,
                LockoutEnabled = true,
            };
            var r = await users.CreateAsync(u, password);
            if (!r.Succeeded)
                throw new ProvisioningException(
                    "CATR-007",
                    string.Join(" ", r.Errors.Select(e => e.Description))
                );
        }
        await using var db = await sp.GetRequiredService<IDbContextFactory<CatalogDbContext>>()
            .CreateDbContextAsync();
        var op = await db.PlatformOperator.FirstOrDefaultAsync(o => o.PloUsrId == u.Id);
        if (op is null)
            db.PlatformOperator.Add(new PlatformOperator { PloUsrId = u.Id, PloRole = role });
        else
        {
            op.PloRole = role;
            op.PloIsActive = true;
        }
        await db.SaveChangesAsync();
        return $"Operador {username} ({role}) pronto.";
    }
}
