/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Security.Claims;
using System.Text.Encodings.Web;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Infrastructure.Identity;
using HortoGest.Infrastructure.Tenancy;
using HortoGest.Infrastructure.Tenancy.Catalog;
using HortoGest.Platform.Auth.Contracts;
using HortoGest.Platform.Http;
using HortoGest.Platform.Security;
using HortoGest.Platform.Tenancy;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace HortoGest.Platform.Auth;

/// <summary>
/// Autenticação (PLT-RF-001): palavra-passe + TOTP (RFC 6238) com códigos de recuperação; cookies para o web (BFF)
/// e tokens bearer para as apps móveis. Baseado no fluxo de MapIdentityApi do ASP.NET Core Identity, sem registo público.
/// </summary>
public static class AuthEndpoints
{
    public static void MapAuth(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/auth")
            .WithTags("Autenticação")
            .AddEndpointFilter<ErrorTranslationFilter>();

        g.MapPost(
                "/login",
                async Task<Results<EmptyHttpResult, ProblemHttpResult>> (
                    LoginRequest req,
                    SignInManager<AppIdentityUser> signIn,
                    UserManager<AppIdentityUser> users,
                    ITenantContext tenant,
                    TenantStore store,
                    IServiceProvider sp,
                    HttpContext http
                ) =>
                {
                    // Multi-empresa (PLT-RF-013): entra-se SEMPRE numa empresa; só membros ativos dessa empresa (cat.TENANT_MEMBERSHIP)
                    if (tenant.Tenant is not { } company)
                        return TypedResults.Problem(
                            title: "Escolha a empresa antes de entrar.",
                            detail: "TenantRequired",
                            statusCode: StatusCodes.Status400BadRequest
                        );
                    var candidate = await users.FindByNameAsync(req.Username);
                    if (
                        candidate is null
                        || await store.MembershipAsync(company.Id, candidate.Id) != "ACTIVE"
                    )
                    {
                        await CatalogLog(
                            sp,
                            company.Id,
                            candidate?.Id,
                            "LOGIN_DENIED",
                            new
                            {
                                username = req.Username[..Math.Min(64, req.Username.Length)],
                                reason = candidate is null ? "unknown" : "not-member",
                            }
                        );
                        return TypedResults.Problem(
                            title: "Utilizador, palavra-passe ou código inválidos.",
                            detail: "Failed",
                            statusCode: StatusCodes.Status401Unauthorized
                        );
                    }
                    var db = sp.GetRequiredService<HortoGestDbContext>();
                    if (!await db.AppUser.AnyAsync(u => u.UsrId == candidate.Id && u.UsrIsActive))
                        return TypedResults.Problem(
                            title: "Utilizador, palavra-passe ou código inválidos.",
                            detail: "Failed",
                            statusCode: StatusCodes.Status401Unauthorized
                        );
                    signIn.AuthenticationScheme = req.UseCookies
                        ? IdentityConstants.ApplicationScheme
                        : IdentityConstants.BearerScheme;
                    var result = await signIn.PasswordSignInAsync(
                        req.Username,
                        req.Password,
                        req.RememberMe,
                        lockoutOnFailure: true
                    );
                    if (result.RequiresTwoFactor)
                    {
                        if (!string.IsNullOrWhiteSpace(req.TwoFactorCode))
                            result = await signIn.TwoFactorAuthenticatorSignInAsync(
                                req.TwoFactorCode.Replace(" ", ""),
                                req.RememberMe,
                                rememberClient: false
                            );
                        else if (!string.IsNullOrWhiteSpace(req.RecoveryCode))
                            result = await signIn.TwoFactorRecoveryCodeSignInAsync(
                                req.RecoveryCode.Replace(" ", "")
                            );
                    }
                    var user = await users.FindByNameAsync(req.Username);
                    db.AuditLog.Add(
                        new AuditLog
                        {
                            AudOccurredAt = DateTime.UtcNow,
                            AudUsrId = user?.Id,
                            AudAction = result.Succeeded ? "LOGIN" : "LOGIN_FAILED",
                            AudEntityName = "APP_USER",
                            AudEntityKey =
                                req.Username.Length > 64 ? req.Username[..64] : req.Username,
                            AudNewValues =
                                $"{{\"result\":\"{result}\",\"channel\":\"{(req.UseCookies ? "web" : "bearer")}\"}}",
                            AudIpAddress = http.Connection.RemoteIpAddress?.ToString(),
                        }
                    );
                    if (result.Succeeded && user is not null)
                    {
                        // a última entrada fica no registo de auditoria (LOGIN); a última entrada na empresa, na pertença (UC-CAT-06)
                        await sp.GetRequiredService<MembershipService>()
                            .TouchAsync(company.Id, user.Id);
                    }
                    await db.SaveChangesAsync();
                    if (result.Succeeded)
                        return TypedResults.Empty; // o SignInManager já escreveu o cookie ou o token
                    var detail =
                        result.IsLockedOut ? "LockedOut"
                        : result.RequiresTwoFactor ? "RequiresTwoFactor"
                        : result.IsNotAllowed ? "NotAllowed"
                        : "Failed";
                    var title = detail switch
                    {
                        "LockedOut" =>
                            "Conta temporariamente bloqueada após várias tentativas falhadas.",
                        "RequiresTwoFactor" => "Introduza o código de verificação (2.º fator).",
                        _ => "Utilizador, palavra-passe ou código inválidos.",
                    };
                    return TypedResults.Problem(
                        title: title,
                        detail: detail,
                        statusCode: StatusCodes.Status401Unauthorized
                    );
                }
            )
            .AllowAnonymous();

        g.MapPost(
                "/refresh",
                async Task<Results<SignInHttpResult, ChallengeHttpResult>> (
                    RefreshRequest req,
                    IOptionsMonitor<BearerTokenOptions> opts,
                    SignInManager<AppIdentityUser> signIn,
                    TimeProvider time,
                    ITenantContext tenant,
                    TenantStore store
                ) =>
                {
                    var ticket = opts.Get(IdentityConstants.BearerScheme)
                        .RefreshTokenProtector.Unprotect(req.RefreshToken);
                    if (
                        ticket?.Properties?.ExpiresUtc is not { } exp
                        || time.GetUtcNow() >= exp
                        || await signIn.ValidateSecurityStampAsync(ticket.Principal) is not { } user
                    )
                        return TypedResults.Challenge();
                    // o token renovado continua preso à mesma empresa, se o acesso a ela continuar ativo
                    if (
                        ticket.Principal.TenantCode() is not { } code
                        || await store.FindAsync(code) is not { IsActive: true } company
                        || await store.MembershipAsync(company.Id, user.Id) != "ACTIVE"
                        || (
                            tenant.Source is "HEADER" or "SUBDOMAIN"
                            && tenant.Tenant!.Id != company.Id
                        )
                    )
                        return TypedResults.Challenge();
                    if (tenant.Tenant?.Id != company.Id)
                        tenant.Switch(company);
                    return TypedResults.SignIn(
                        await signIn.CreateUserPrincipalAsync(user),
                        authenticationScheme: IdentityConstants.BearerScheme
                    );
                }
            )
            .AllowAnonymous();

        g.MapPost("/logout", async (SignInManager<AppIdentityUser> signIn) =>
            {
                await signIn.SignOutAsync();
                return Results.NoContent();
            })
            .RequireAuthorization();

        g.MapGet("/me", (ClaimsPrincipal user, HortoGestDbContext db, ITenantContext tenant) =>
                Me(user, db, tenant)
            )
            .RequireAuthorization();

        // ------------------------------------------------------------- empresas do utilizador e troca de empresa (PLT-RF-013)
        g.MapGet("/tenants", async (ClaimsPrincipal user, TenantStore store) =>
                user.UserId() is { } uid
                    ? Results.Ok((await store.TenantsOfAsync(uid)).Select(TenantEndpoints.Public))
                    : Results.Unauthorized()
            )
            .RequireAuthorization();

        g.MapPost(
                "/switch",
                async (
                    SwitchTenantRequest req,
                    ClaimsPrincipal principal,
                    UserManager<AppIdentityUser> users,
                    SignInManager<AppIdentityUser> signIn,
                    ITenantContext tenant,
                    TenantStore store,
                    IServiceProvider sp
                ) =>
                {
                    var user = await users.GetUserAsync(principal);
                    if (user is null)
                        return Results.Unauthorized();
                    if (
                        await store.FindAsync(req.Tenant.Trim()) is not { IsActive: true } target
                        || await store.MembershipAsync(target.Id, user.Id) != "ACTIVE"
                    )
                        return Problems.Rule(
                            "PLT-RF-013",
                            "Não tem acesso a essa empresa.",
                            StatusCodes.Status403Forbidden
                        );
                    if (tenant.Source == "SUBDOMAIN" && tenant.Tenant!.Id != target.Id)
                        return Problems.Rule(
                            "PLT-RF-013",
                            "Neste endereço só se pode usar a empresa do subdomínio.",
                            StatusCodes.Status409Conflict
                        );
                    await using (var scope = sp.GetRequiredService<TenantRunner>().Scope(target)) // o DbContext deste pedido já está ligado à empresa atual
                    {
                        var db = scope.ServiceProvider.GetRequiredService<HortoGestDbContext>();
                        if (!await db.AppUser.AnyAsync(u => u.UsrId == user.Id && u.UsrIsActive))
                            return Problems.Rule(
                                "PLT-RF-013",
                                "O seu utilizador não está ativo nessa empresa.",
                                StatusCodes.Status403Forbidden
                            );
                    }
                    tenant.Switch(target);
                    await CatalogLog(
                        sp,
                        target.Id,
                        user.Id,
                        "SWITCH",
                        new { from = principal.TenantCode() }
                    );
                    signIn.AuthenticationScheme = req.UseCookies
                        ? IdentityConstants.ApplicationScheme
                        : IdentityConstants.BearerScheme;
                    await signIn.SignInAsync(user, isPersistent: false); // cookie reescrito ou novos tokens na resposta
                    return Results.Empty;
                }
            )
            .RequireAuthorization();

        // ------------------------------------------------------------- 2FA (acessível sem 2FA para permitir a ativação, PLTR-001)
        g.MapGet(
                "/2fa",
                async (
                    ClaimsPrincipal principal,
                    UserManager<AppIdentityUser> users,
                    UrlEncoder enc
                ) =>
                {
                    var user = await users.GetUserAsync(principal);
                    if (user is null)
                        return Results.Unauthorized();
                    var key = await users.GetAuthenticatorKeyAsync(user);
                    if (string.IsNullOrEmpty(key) && !user.TwoFactorEnabled)
                    {
                        await users.ResetAuthenticatorKeyAsync(user);
                        key = await users.GetAuthenticatorKeyAsync(user);
                    }
                    var uri = user.TwoFactorEnabled
                        ? null
                        : $"otpauth://totp/{enc.Encode("HortoGest")}:{enc.Encode(user.UserName!)}?secret={key}&issuer={enc.Encode("HortoGest")}&digits=6";
                    return Results.Ok(
                        new
                        {
                            isEnabled = user.TwoFactorEnabled,
                            sharedKey = user.TwoFactorEnabled ? null : key,
                            authenticatorUri = uri,
                            recoveryCodesLeft = await users.CountRecoveryCodesAsync(user),
                        }
                    );
                }
            )
            .RequireAuthorization();

        g.MapPost(
                "/2fa/enable",
                async (
                    EnableTwoFactorRequest req,
                    ClaimsPrincipal principal,
                    UserManager<AppIdentityUser> users,
                    HortoGestDbContext db,
                    CredentialService credentials
                ) =>
                {
                    var user = await users.GetUserAsync(principal);
                    if (user is null)
                        return Results.Unauthorized();
                    var ok = await users.VerifyTwoFactorTokenAsync(
                        user,
                        users.Options.Tokens.AuthenticatorTokenProvider,
                        req.Code.Replace(" ", "")
                    );
                    if (!ok)
                        return Problems.Rule("PLT-RF-001", "Código de verificação inválido.");
                    await users.SetTwoFactorEnabledAsync(user, true);
                    var codes = await users.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
                    await credentials.SetTwoFactorAsync(user.Id, true);
                    db.AuditLog.Add(
                        new AuditLog
                        {
                            AudOccurredAt = DateTime.UtcNow,
                            AudUsrId = user.Id,
                            AudAction = "ENABLE_2FA",
                            AudEntityName = "APP_USER",
                            AudEntityKey = user.Id.ToString(),
                        }
                    );
                    await db.SaveChangesAsync();
                    return Results.Ok(new { recoveryCodes = codes });
                }
            )
            .RequireAuthorization();

        g.MapPost(
                "/password",
                async (
                    ChangePasswordRequest req,
                    ClaimsPrincipal principal,
                    UserManager<AppIdentityUser> users
                ) =>
                {
                    var user = await users.GetUserAsync(principal);
                    if (user is null)
                        return Results.Unauthorized();
                    var r = await users.ChangePasswordAsync(
                        user,
                        req.CurrentPassword,
                        req.NewPassword
                    );
                    return r.Succeeded
                        ? Results.NoContent()
                        : Problems.Rules(
                            r.Errors.Select(e => new Domain.Shared.RuleViolation(
                                    "PASSWORD",
                                    e.Description
                                ))
                                .ToList()
                        );
                }
            )
            .RequireAuthorization(Policies.Mfa);
    }

    /// <summary>Regista uma operação no catálogo (cat.TENANT_EVENT).</summary>
    internal static async Task CatalogLog(
        IServiceProvider sp,
        int? tenantId,
        Guid? userId,
        string action,
        object details
    )
    {
        await using var cat = await sp.GetRequiredService<IDbContextFactory<CatalogDbContext>>()
            .CreateDbContextAsync();
        cat.TenantEvent.Add(
            new TenantEvent
            {
                TneTntId = tenantId,
                TneUsrId = userId,
                TneAction = action,
                TneDetails = System.Text.Json.JsonSerializer.Serialize(details),
            }
        );
        await cat.SaveChangesAsync();
    }

    private static async Task<IResult> Me(
        ClaimsPrincipal user,
        HortoGestDbContext db,
        ITenantContext tenant
    )
    {
        if (user.UserId() is not { } uid)
            return Results.Unauthorized();
        var app = await db
            .AppUser.AsNoTracking()
            .Where(u => u.UsrId == uid)
            .Select(u => new
            {
                u.UsrId,
                u.UsrUsername,
                u.UsrDisplayName,
                u.UsrEmail,
                u.UsrEmpId,
                u.UsrLocale,
            })
            .FirstOrDefaultAsync();
        if (app is null)
            return Results.Unauthorized();
        return Results.Ok(
            new
            {
                id = app.UsrId,
                username = app.UsrUsername,
                displayName = app.UsrDisplayName,
                email = app.UsrEmail,
                employeeId = app.UsrEmpId,
                locale = app.UsrLocale,
                twoFactorEnabled = user.HasClaim(Claims.Mfa, "true"),
                roles = user.FindAll(ClaimTypes.Role).Select(c => c.Value).Distinct().ToArray(),
                vesselScopes = user.FindAll(Claims.Vessel).Select(c => c.Value).ToArray(),
                tenant = tenant.Tenant is { } t ? TenantEndpoints.Public(t) : null,
            }
        );
    }
}
