/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Security.Claims;
using System.Text.Json.Nodes;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Infrastructure.Identity;
using HortoGest.Infrastructure.Persistence;
using HortoGest.Infrastructure.Tenancy;
using HortoGest.Infrastructure.Users;
using HortoGest.Platform.Admin.Contracts;
using HortoGest.Platform.Data;
using HortoGest.Platform.Devices;
using HortoGest.Platform.Http;
using HortoGest.Platform.Http.Contracts;
using HortoGest.Platform.Security;
using HortoGest.Platform.Sync;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Platform.Admin;

/// <summary>Administração da plataforma (PLT-RF-002..006, 008, 009).</summary>
public static class AdminEndpoints
{
    /// <summary>Tabelas de apoio editáveis pelo Administrador (PLT-RF-004). Todas legíveis por qualquer utilizador autenticado.</summary>
    public static readonly HashSet<string> ReferenceTables = new(StringComparer.OrdinalIgnoreCase)
    {
        "COUNTRY",
        "ADMIN_SUBDIVISION",
        "CURRENCY",
        "EXCHANGE_RATE",
        "UNIT_OF_MEASURE",
        "PORT_TYPE",
        "PORT",
        "ID_DOCUMENT_TYPE",
        "BANK",
        "VESSEL_TYPE",
        "VESSEL_ENGINE_TYPE",
        "FISHING_GEAR_TYPE",
        "VESSEL_STATUS",
        "VESSEL_EQUIPMENT_TYPE",
        "CERTIFICATE_TYPE",
        "VESSEL_EVENTS_TYPE",
        "EVENTS_TYPE_INFO",
        "EMPLOYEE_TYPE",
        "EMPLOYEE_JOB_CATEGORY",
        "FISH_FAMILY",
        "FISH",
        "FISHING_AREA",
        "BOATS",
        "TAX_RATE",
        "TAX_EXEMPTION_REASON",
        "PAYMENT_METHOD",
    };

    /// <summary>Listas só de leitura (domínios do sistema).</summary>
    public static readonly HashSet<string> ReadOnlyLookups = new(StringComparer.OrdinalIgnoreCase)
    {
        "VESSEL_LIFECYCLE",
        "APP_ROLE",
    };

    public static void MapAdmin(this IEndpointRouteBuilder app)
    {
        // ------------------------------------------------------------------ dados de referência
        var refs = app.MapApiGroup("/plt/reference", "Tabelas de apoio");
        refs.MapGet("/", (TableCatalog cat) =>
            Results.Ok(
                ReferenceTables
                    .Concat(ReadOnlyLookups)
                    .Order()
                    .Select(n => cat.Get(n))
                    .Select(t => new
                    {
                        name = t.Name,
                        logical = t.Logical,
                        description = t.Description,
                        editable = ReferenceTables.Contains(t.Name),
                        pk = t.PkColumn,
                        columns = t
                            .Columns.Where(c => !t.IsAuditColumn(c.Name))
                            .Select(c => new
                            {
                                name = c.Name.ToLowerInvariant(),
                                c.Type,
                                nullable = c.Nullable,
                                c.Default,
                                c.Fk,
                                description = c.Description,
                                pk = c.Pk,
                            }),
                    })
            )
        );
        refs.MapGet("/{table}", async (string table, TableCatalog cat, GenericRows rows) =>
            Allowed(table, cat) is { } t
                ? Results.Ok(await rows.ListAsync(t))
                : Problems.NotFound("Tabela")
        );
        refs.MapPost(
                "/{table}",
                async (
                    string table,
                    JsonObject body,
                    TableCatalog cat,
                    ReferenceDataService rows
                ) =>
                {
                    if (Editable(table, cat) is not { } t)
                        return Results.Forbid();
                    return Results.Ok(await rows.InsertAsync(t, Clean(t, body, keepPk: true)));
                }
            )
            .RequireAuthorization(Policies.Admin);
        refs.MapPut(
                "/{table}/{key}",
                async (
                    string table,
                    string key,
                    JsonObject body,
                    HttpRequest req,
                    TableCatalog cat,
                    ReferenceDataService rows
                ) =>
                {
                    if (Editable(table, cat) is not { } t)
                        return Results.Forbid();
                    var updated = await rows.UpdateAsync(
                        t,
                        key,
                        Clean(t, body, keepPk: false),
                        req.IfMatch()
                    );
                    return updated is null
                        ? Problems.Conflict("Registo inexistente ou alterado por outro utilizador.")
                        : Results.Ok(updated);
                }
            )
            .RequireAuthorization(Policies.Admin);
        refs.MapDelete(
                "/{table}/{key}",
                async (string table, string key, TableCatalog cat, ReferenceDataService rows) =>
                {
                    if (Editable(table, cat) is not { } t)
                        return Results.Forbid();
                    return await rows.DeleteAsync(t, key) == 1
                        ? Results.NoContent()
                        : Problems.NotFound("Registo");
                }
            )
            .RequireAuthorization(Policies.Admin);

        // ------------------------------------------------------------------ utilizadores e papéis
        var users = app.MapApiGroup("/plt/users", "Utilizadores")
            .RequireAuthorization(Policies.Admin);
        users.MapGet("/roles", async (HortoGestDbContext db) =>
            Results.Ok(
                await db
                    .AppRole.AsNoTracking()
                    .OrderBy(r => r.RolCode)
                    .Select(r => new
                    {
                        code = r.RolCode,
                        name = r.RolName,
                        description = r.RolDescription,
                    })
                    .ToListAsync()
            )
        );
        users.MapGet("/", async (HortoGestDbContext db, UserManager<AppIdentityUser> um) =>
        {
            var list = await db
                .AppUser.AsNoTracking()
                .OrderBy(u => u.UsrUsername)
                .Select(u => new
                {
                    id = u.UsrId,
                    username = u.UsrUsername,
                    displayName = u.UsrDisplayName,
                    email = u.UsrEmail,
                    phone = u.UsrPhone,
                    employeeId = u.UsrEmpId,
                    isActive = u.UsrIsActive,
                    twoFactorEnabled = u.UserCredential != null
                        && u.UserCredential.UcrTwoFactorEnabled,
                    lastLoginAt = db
                        .AuditLog.Where(a => a.AudUsrId == u.UsrId && a.AudAction == "LOGIN")
                        .Max(a => (DateTime?)a.AudOccurredAt),
                    rowVersion = u.UsrRowVersion,
                    roles = u
                        .UserRole.Select(r => new
                        {
                            role = r.UrsRolCode,
                            vesselId = r.UrsVslId,
                            validTo = r.UrsValidTo,
                        })
                        .ToList(),
                })
                .ToListAsync();
            var now = DateTimeOffset.UtcNow;
            var locked = um
                .Users.Where(x => x.LockoutEnd != null)
                .Select(x => new { x.Id, x.LockoutEnd })
                .AsEnumerable()
                .Where(x => x.LockoutEnd > now)
                .Select(x => x.Id)
                .ToHashSet();
            return Results.Ok(
                list.Select(u => new
                {
                    u.id,
                    u.username,
                    u.displayName,
                    u.email,
                    u.phone,
                    u.employeeId,
                    u.isActive,
                    u.twoFactorEnabled,
                    u.lastLoginAt,
                    u.rowVersion,
                    u.roles,
                    lockedOut = locked.Contains(u.id),
                })
            );
        });
        // Utilizadores globais (ADR-022): o mesmo utilizador pode pertencer a várias empresas; aqui cria-se o perfil local
        // (plt.APP_USER + papéis) e a associação no catálogo. Um utilizador que já exista noutra empresa é associado,
        // desde que se indique o mesmo e-mail (a palavra-passe e o 2FA continuam a ser os dele).
        users.MapPost(
            "/",
            async (
                CreateUserRequest req,
                HortoGestDbContext db,
                UserManager<AppIdentityUser> um,
                ITenantContext tenant,
                MembershipService members,
                TenantUserService usersSvc,
                CredentialService credentials,
                ClaimsPrincipal me
            ) =>
            {
                var bad = req
                    .Roles.Where(r => !Roles.All.Contains(r.Role))
                    .Select(r => r.Role)
                    .ToList();
                if (bad.Count > 0)
                    return Problems.Rule(
                        "PLT-RF-002",
                        $"Papéis desconhecidos: {string.Join(", ", bad)}."
                    );
                var company = tenant.Tenant!;
                var identity = await um.FindByNameAsync(req.Username);
                var linked = identity is not null;
                if (identity is not null)
                {
                    if (
                        !string.Equals(
                            identity.Email,
                            req.Email,
                            StringComparison.OrdinalIgnoreCase
                        )
                    )
                        return Problems.Rule(
                            "PLT-RF-002",
                            "Já existe um utilizador com esse nome (noutra empresa). Para o associar a esta empresa indique o mesmo e-mail."
                        );
                    if (await db.AppUser.AnyAsync(u => u.UsrId == identity.Id))
                        return Problems.Rule(
                            "PLT-RF-002",
                            "O utilizador já pertence a esta empresa."
                        );
                }
                else
                {
                    identity = new AppIdentityUser
                    {
                        Id = Guid.CreateVersion7(),
                        UserName = req.Username,
                        Email = req.Email,
                        PhoneNumber = req.Phone,
                        LockoutEnabled = true,
                    };
                    var created = await um.CreateAsync(identity, req.Password);
                    if (!created.Succeeded)
                        return Problems.Rules(
                            created
                                .Errors.Select(e => new Domain.Shared.RuleViolation(
                                    "PLT-RF-002",
                                    e.Description
                                ))
                                .ToList()
                        );
                }
                var id = identity.Id;
                try
                {
                    var u = await usersSvc.EnsureAsync(
                        id,
                        req.Username,
                        req.DisplayName,
                        identity.Email!,
                        [],
                        me.UserId()
                    );
                    await usersSvc.UpdateAsync(u, x =>
                    {
                        x.UsrPhone = req.Phone;
                        x.UsrEmpId = req.EmployeeId;
                    });
                    await usersSvc.SetRolesAsync(
                        id,
                        req.Roles.Select(r => (r.Role, r.VesselId, r.ValidTo))
                    );
                    await credentials.SetTwoFactorAsync(id, identity.TwoFactorEnabled);
                    await members.AddAsync(
                        company.Id,
                        id,
                        req.Roles.Any(r => r.Role == Roles.Admin),
                        me.UserId()
                    );
                }
                catch
                {
                    if (!linked)
                        await um.DeleteAsync(identity); // compensação (duas bases: catálogo e empresa)
                    throw;
                }
                return Results.Created($"/api/v1/plt/users/{id}", new { id, linked });
            }
        );
        users.MapPut(
            "/{id:guid}",
            async (
                Guid id,
                UpdateUserRequest req,
                HttpRequest http,
                HortoGestDbContext db,
                UserManager<AppIdentityUser> um,
                ClaimsPrincipal me,
                ITenantContext tenant,
                MembershipService members,
                TenantUserService usersSvc
            ) =>
            {
                var u = await db
                    .AppUser.Include(x => x.UserRole)
                    .FirstOrDefaultAsync(x => x.UsrId == id);
                if (u is null)
                    return Problems.NotFound("Utilizador");
                if (http.IfMatch() is { } v && v != u.UsrRowVersion)
                    return Problems.Conflict("O utilizador foi alterado por outra pessoa.");
                // a própria conta e o próprio papel de Administrador: regras PLT-RF-002 (AppUserRules, UserRoleRules)
                var shared = await members.CountTenantsAsync(id) > 1;
                if (
                    shared
                    && !string.Equals(req.Email, u.UsrEmail, StringComparison.OrdinalIgnoreCase)
                )
                    return Problems.Rule(
                        "PLT-RF-002",
                        "O utilizador pertence a outras empresas: o e-mail só pode ser alterado na Gestão de Empresas."
                    );
                var wasActive = u.UsrIsActive;
                await usersSvc.UpdateAsync(u, x =>
                {
                    x.UsrDisplayName = req.DisplayName;
                    x.UsrEmail = req.Email;
                    x.UsrPhone = req.Phone;
                    x.UsrEmpId = req.EmployeeId;
                    x.UsrIsActive = req.IsActive;
                });
                await usersSvc.SetRolesAsync(
                    id,
                    req.Roles.Select(r => (r.Role, r.VesselId, r.ValidTo))
                );
                if (wasActive != req.IsActive)
                    await members.SetStatusAsync(tenant.Tenant!.Id, id, req.IsActive, me.UserId()); // acesso a esta empresa (as outras não mudam)
                var identity = await um.FindByIdAsync(id.ToString());
                if (identity is not null && !shared)
                {
                    identity.Email = req.Email;
                    identity.PhoneNumber = req.Phone;
                    await um.UpdateAsync(identity);
                    if (!req.IsActive)
                        await um.UpdateSecurityStampAsync(identity); // invalida sessões e tokens existentes
                }
                return Results.NoContent();
            }
        );
        users.MapPost(
            "/{id:guid}/reset-2fa",
            async (
                Guid id,
                UserManager<AppIdentityUser> um,
                HortoGestDbContext db,
                MembershipService members,
                CredentialService credentials
            ) =>
            {
                if (!await db.AppUser.AnyAsync(u => u.UsrId == id))
                    return Problems.NotFound("Utilizador");
                if (await members.CountTenantsAsync(id) > 1)
                    return SharedCredentials();
                var identity = await um.FindByIdAsync(id.ToString());
                if (identity is null)
                    return Problems.NotFound("Utilizador");
                await um.SetTwoFactorEnabledAsync(identity, false);
                await um.ResetAuthenticatorKeyAsync(identity);
                await um.UpdateSecurityStampAsync(identity);
                await credentials.SetTwoFactorAsync(id, false);
                return Results.NoContent();
            }
        );
        users.MapPost(
            "/{id:guid}/reset-password",
            async (
                Guid id,
                ParameterUpdate body,
                UserManager<AppIdentityUser> um,
                HortoGestDbContext db,
                MembershipService members
            ) =>
            {
                if (!await db.AppUser.AnyAsync(u => u.UsrId == id))
                    return Problems.NotFound("Utilizador");
                if (await members.CountTenantsAsync(id) > 1)
                    return SharedCredentials();
                var identity = await um.FindByIdAsync(id.ToString());
                if (identity is null)
                    return Problems.NotFound("Utilizador");
                var token = await um.GeneratePasswordResetTokenAsync(identity);
                var r = await um.ResetPasswordAsync(identity, token, body.Value);
                await um.SetLockoutEndDateAsync(identity, null);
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
        );

        // ------------------------------------------------------------------ dispositivos (PLT-RF-003, PLTR-003)
        var dev = app.MapApiGroup("/plt/devices", "Dispositivos");
        dev.MapPost(
            "/register",
            async (
                RegisterDeviceRequest req,
                DeviceRegistrationService devices,
                SyncService sync,
                DeviceApprovalService approvals
            ) =>
            {
                // tipo de dispositivo: regra PLT-RF-003 (DeviceRules); a versão da app fica no ponto de sincronização (ADR-PLT-04)
                var d = await devices.RegisterAsync(
                    req.DeviceId,
                    req.Name,
                    req.DeviceType,
                    req.Model,
                    req.SerialNo,
                    req.PublicKeyPem
                );
                await sync.TouchAsync(d.DevId, req.AppVersion);
                return Results.Ok(
                    new
                    {
                        id = d.DevId,
                        status = await approvals.StatusAsync(d.DevId) ?? "PENDING",
                        assignedVesselId = d.DevAssignedVslId,
                    }
                );
            }
        );
        dev.MapGet("/{id:guid}/status", async (Guid id, HortoGestDbContext db) =>
            await db
                .Device.AsNoTracking()
                .Where(d => d.DevId == id)
                .Select(d => new
                {
                    id = d.DevId,
                    status = d.StatusView!.Status,
                    assignedVesselId = d.DevAssignedVslId,
                })
                .FirstOrDefaultAsync()
                is { } s
                ? Results.Ok(s)
                : Problems.NotFound("Dispositivo")
        );
        var devAdmin = dev.MapGroup("").RequireAuthorization(Policies.Admin);
        devAdmin.MapGet("/", async (HortoGestDbContext db) =>
            Results.Ok(
                await db
                    .Device.AsNoTracking()
                    .OrderBy(d => d.DevName)
                    .Select(d => new
                    {
                        id = d.DevId,
                        name = d.DevName,
                        type = d.DevDeviceType,
                        model = d.DevModel,
                        serialNo = d.DevSerialNo,
                        status = d.StatusView!.Status,
                        assignedVesselId = d.DevAssignedVslId,
                        assignedVesselName = d.DevAssignedVsl != null
                            ? d.DevAssignedVsl.VslName
                            : null,
                        appVersion = d.StatusView.AppVersion,
                        lastSyncAt = d.StatusView.LastSyncAt,
                        pendingMutations = d.SyncInbox.Count(i => i.SyiStatus == "RECEIVED"),
                        rowVersion = d.DevRowVersion,
                    })
                    .ToListAsync()
            )
        );
        devAdmin.MapPut(
            "/{id:guid}",
            async (Guid id, UpdateDeviceRequest req, DeviceRegistrationService devices) =>
                await devices.UpdateAsync(id, req.Name, req.AssignedVesselId)
                    ? Results.NoContent()
                    : Problems.NotFound("Dispositivo")
        );
        devAdmin.MapPost(
            "/{id:guid}/approve",
            (Guid id, DeviceApprovalService approvals, ClaimsPrincipal me) =>
                Decide(approvals, id, DeviceApprovalService.Approved, me)
        );
        // PLTR-003: o bloqueio publica plt.device.blocked.v1 e o FSS fecha as séries de faturação do dispositivo
        devAdmin.MapPost(
            "/{id:guid}/block",
            (Guid id, DeviceApprovalService approvals, ClaimsPrincipal me) =>
                Decide(approvals, id, DeviceApprovalService.Blocked, me)
        );

        // ------------------------------------------------------------------ cópias de segurança (UC-PLT-10)
        var bkp = app.MapApiGroup("/plt/backups", "Cópias de segurança")
            .RequireAuthorization(Policies.Admin);
        bkp.MapGet("/", async (BackupService backups) =>
            Results.Ok(
                (await backups.ListAsync()).Select(b => new
                {
                    id = b.BkrId,
                    startedAt = b.BkrStartedAt,
                    finishedAt = b.BkrFinishedAt,
                    sizeBytes = b.BkrSizeBytes,
                    location = b.BkrLocation,
                    result = b.BkrResult,
                    message = b.BkrMessage,
                })
            )
        );
        bkp.MapPost("/", async (BackupStartRequest req, BackupService backups) =>
            Results.Ok(new { id = (await backups.StartAsync(req.Location)).BkrId })
        );
        bkp.MapPost(
            "/{id:int}/finish",
            async (int id, BackupFinishRequest req, BackupService backups) =>
                await backups.FinishAsync(id, req.Ok, req.SizeBytes, req.Message) is null
                    ? Problems.NotFound("Cópia de segurança")
                    : Results.NoContent()
        );

        // ------------------------------------------------------------------ parâmetros (PLT-RF-005)
        var par = app.MapApiGroup("/plt/parameters", "Parâmetros");
        par.MapGet("/", async (HortoGestDbContext db) =>
            Results.Ok(
                await db
                    .SystemParameter.AsNoTracking()
                    .OrderBy(p => p.ParModule)
                    .ThenBy(p => p.ParCode)
                    .Select(p => new
                    {
                        code = p.ParCode,
                        module = p.ParModule,
                        value = p.ParValue,
                        dataType = p.ParDataType,
                        unit = p.ParUomCode,
                        description = p.ParDescription,
                        rowVersion = p.ParRowVersion,
                    })
                    .ToListAsync()
            )
        );
        par.MapPut(
                "/{code}",
                async (
                    string code,
                    ParameterUpdate body,
                    HttpRequest http,
                    SystemParameterService parameters
                ) =>
                {
                    // valor conforme o tipo: regra PLT-RF-005 (SystemParameterRules)
                    var p = await parameters.SetAsync(code, body.Value, http.IfMatch());
                    return p is null
                        ? Problems.NotFound("Parâmetro")
                        : Results.Ok(
                            new
                            {
                                code,
                                value = p.ParValue,
                                rowVersion = p.ParRowVersion,
                            }
                        );
                }
            )
            .RequireAuthorization(Policies.Admin);

        // ------------------------------------------------------------------ auditoria (PLT-RF-008)
        app.MapApiGroup("/plt/audit", "Auditoria")
            .RequireAuthorization(p =>
                p.RequireRole(Roles.Admin, Roles.Accountant).RequireClaim(Claims.Mfa, "true")
            )
            .MapGet(
                "/",
                async (
                    HortoGestDbContext db,
                    string? entity,
                    string? key,
                    string? action,
                    Guid? userId,
                    DateTime? from,
                    DateTime? to,
                    int page = 1,
                    int size = 50
                ) =>
                {
                    var q = db.AuditLog.AsNoTracking().AsQueryable();
                    if (!string.IsNullOrWhiteSpace(entity))
                        q = q.Where(a => a.AudEntityName == entity.ToUpperInvariant());
                    if (!string.IsNullOrWhiteSpace(key))
                        q = q.Where(a => a.AudEntityKey == key);
                    if (!string.IsNullOrWhiteSpace(action))
                        q = q.Where(a => a.AudAction == action);
                    if (userId is not null)
                        q = q.Where(a => a.AudUsrId == userId);
                    if (from is not null)
                        q = q.Where(a => a.AudOccurredAt >= from.Value.ToUniversalTime());
                    if (to is not null)
                        q = q.Where(a => a.AudOccurredAt < to.Value.ToUniversalTime());
                    size = Math.Clamp(size, 1, 200);
                    var total = await q.CountAsync();
                    var items = await q.OrderByDescending(a => a.AudId)
                        .Skip((Math.Max(page, 1) - 1) * size)
                        .Take(size)
                        .Select(a => new
                        {
                            id = a.AudId,
                            at = a.AudOccurredAt,
                            userId = a.AudUsrId,
                            user = db
                                .AppUser.Where(u => u.UsrId == a.AudUsrId)
                                .Select(u => u.UsrUsername)
                                .FirstOrDefault(),
                            deviceId = a.AudDevId,
                            action = a.AudAction,
                            entity = a.AudEntityName,
                            key = a.AudEntityKey,
                            oldValues = a.AudOldValues,
                            newValues = a.AudNewValues,
                            ip = a.AudIpAddress,
                        })
                        .ToListAsync();
                    return Results.Ok(new Page<object>(items, total));
                }
            );

        // ------------------------------------------------------------------ notificações (PLT-RF-009)
        var ntf = app.MapApiGroup("/plt/notifications", "Notificações");
        ntf.MapGet(
            "/",
            async (ClaimsPrincipal me, HortoGestDbContext db, bool unreadOnly = false) =>
            {
                var uid = me.UserId();
                var q = db.Notification.AsNoTracking().Where(n => n.NtfUsrId == uid);
                if (unreadOnly)
                    q = q.Where(n => n.NtfReadAt == null);
                return Results.Ok(
                    new
                    {
                        unread = await db.Notification.CountAsync(n =>
                            n.NtfUsrId == uid && n.NtfReadAt == null
                        ),
                        items = await q.OrderByDescending(n => n.NtfUid)
                            .Take(50)
                            .Select(n => new
                            {
                                id = n.NtfUid,
                                type = n.NtfNotificationType,
                                severity = n.NtfSeverity,
                                title = n.NtfTitle,
                                body = n.NtfBody,
                                entity = n.NtfEntityName,
                                key = n.NtfEntityKey,
                                sentAt = n.NtfSentAt,
                                readAt = n.NtfReadAt,
                            })
                            .ToListAsync(),
                    }
                );
            }
        );
        ntf.MapPost("/{id:guid}/read", async (Guid id, ClaimsPrincipal me, HortoGestDbContext db) =>
        {
            var uid = me.UserId();
            await db.UpdateEachAsync(
                db.Notification.Where(n => n.NtfUid == id && n.NtfUsrId == uid),
                it_ =>
                {
                    it_.NtfReadAt = DateTime.UtcNow;
                    it_.NtfStatus = "READ";
                }
            );
            return Results.NoContent();
        });
        ntf.MapPost("/read-all", async (ClaimsPrincipal me, HortoGestDbContext db) =>
        {
            var uid = me.UserId();
            await db.UpdateEachAsync(
                db.Notification.Where(n => n.NtfUsrId == uid && n.NtfReadAt == null),
                it_ =>
                {
                    it_.NtfReadAt = DateTime.UtcNow;
                    it_.NtfStatus = "READ";
                }
            );
            return Results.NoContent();
        });

        // ------------------------------------------------------------------ PIN do POS do próprio utilizador (FSS-RN-004, FSSR-006)
        var me = app.MapApiGroup("/plt/me", "Perfil");
        me.MapPut(
            "/pos-pin",
            async (
                ParameterUpdate body,
                ClaimsPrincipal user,
                HortoGestDbContext db,
                CredentialService credentials
            ) =>
            {
                var uid = user.UserId();
                try
                {
                    await credentials.SetPinAsync(uid!.Value, body.Value);
                }
                catch (ArgumentException e)
                {
                    return Problems.Rule("FSS-RN-004", e.Message);
                }
                db.AuditLog.Add(
                    new AuditLog
                    {
                        AudOccurredAt = DateTime.UtcNow,
                        AudUsrId = uid,
                        AudAction = "SET_POS_PIN",
                        AudEntityName = "APP_USER",
                        AudEntityKey = uid.ToString()!,
                    }
                );
                await db.SaveChangesAsync();
                return Results.NoContent();
            }
        );
        me.MapGet("/pos-pin", async (ClaimsPrincipal user, CredentialService credentials) =>
            Results.Ok(new { isSet = await credentials.HasPinAsync(user.UserId()!.Value) })
        );
    }

    private static async Task<IResult> Decide(
        DeviceApprovalService approvals,
        Guid id,
        string decision,
        ClaimsPrincipal me
    ) =>
        await approvals.DecideAsync(id, decision, me.UserId())
            ? Results.Ok(new { id, status = await approvals.StatusAsync(id) })
            : Problems.NotFound("Dispositivo");

    private static TableCatalog.Table? Allowed(string name, TableCatalog cat) =>
        ReferenceTables.Contains(name) || ReadOnlyLookups.Contains(name) ? cat.Find(name) : null;

    private static TableCatalog.Table? Editable(string name, TableCatalog cat) =>
        ReferenceTables.Contains(name) ? cat.Find(name) : null;

    private static JsonObject Clean(TableCatalog.Table t, JsonObject body, bool keepPk)
    {
        var o = new JsonObject();
        foreach (var (k, v) in body)
        {
            var c = t.Col(k);
            if (c is null || t.IsAuditColumn(c.Name))
                continue;
            if (c.Pk && (!keepPk || c.Type.Contains("IDENTITY")))
                continue;
            o[c.Name.ToLowerInvariant()] = v?.DeepClone();
        }
        return o;
    }

    private static IResult SharedCredentials() =>
        Problems.Rule(
            "PLT-RF-002",
            "As credenciais deste utilizador são partilhadas com outras empresas: a reposição da palavra-passe/2FA é feita na Gestão de Empresas."
        );
}
