/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Infrastructure.Ownership;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Infrastructure.Users;

/// <summary>
/// UC-PLT-02 — utilizadores e papéis de uma empresa (plt.APP_USER e plt.USER_ROLE). É o único serviço que os escreve:
/// o backoffice (administração) e a Gestão de Empresas (convite do administrador, UC-CAT-06) chamam-no.
/// </summary>
[UseCase("UC-PLT-02")]
[Owns(typeof(AppUser))]
[OwnsPart(typeof(UserRole), typeof(AppUser))]
public sealed class TenantUserService(HortoGestDbContext db) : OwnerService(db)
{
    /// <summary>Cria o perfil local (se não existir), reativa-o e acrescenta os papéis globais indicados.</summary>
    public async Task<AppUser> EnsureAsync(
        Guid id,
        string username,
        string displayName,
        string email,
        IEnumerable<string> roles,
        Guid? by,
        CancellationToken ct = default
    )
    {
        var app = await Db
            .AppUser.Include(x => x.UserRole)
            .FirstOrDefaultAsync(x => x.UsrId == id, ct);
        if (app is null)
        {
            app = new AppUser
            {
                UsrId = id,
                UsrUsername = username,
                UsrDisplayName = displayName,
                UsrEmail = email,
                UsrCreatedBy = by,
            };
            Db.AppUser.Add(app);
        }
        app.UsrIsActive = true;
        foreach (var role in roles)
            if (!app.UserRole.Any(r => r.UrsRolCode == role && r.UrsVslId == null))
                Db.UserRole.Add(new UserRole { UrsUsrId = id, UrsRolCode = role });
        await SaveAsync(ct);
        return app;
    }

    /// <summary>Atualiza nome, contacto, empregado associado e estado.</summary>
    public async Task UpdateAsync(AppUser u, Action<AppUser> change, CancellationToken ct = default)
    {
        change(u);
        await SaveAsync(ct);
    }

    /// <summary>Substitui os papéis do utilizador (globais e por embarcação).</summary>
    public async Task SetRolesAsync(
        Guid id,
        IEnumerable<(string Role, int? VesselId, DateOnly? ValidTo)> roles,
        CancellationToken ct = default
    )
    {
        var current = await Db.UserRole.Where(r => r.UrsUsrId == id).ToListAsync(ct);
        var wanted = roles.ToList();
        Db.UserRole.RemoveRange(current);
        foreach (var w in wanted)
            Db.UserRole.Add(
                new UserRole
                {
                    UrsUsrId = id,
                    UrsRolCode = w.Role,
                    UrsVslId = w.VesselId,
                    UrsValidTo = w.ValidTo,
                }
            );
        await SaveAsync(ct);
    }

    /// <summary>Ativa ou desativa o utilizador na empresa.</summary>
    public async Task SetActiveAsync(Guid id, bool active, CancellationToken ct = default)
    {
        var u = await Db.AppUser.FirstOrDefaultAsync(x => x.UsrId == id, ct)
            ?? throw new HortoGest.Domain.Shared.NotFoundException("Utilizador inexistente.");
        u.UsrIsActive = active;
        await SaveAsync(ct);
    }
}
