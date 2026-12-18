/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Infrastructure.Ownership;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Platform.Security;

/// <summary>
/// UC-PLT-14 — credenciais locais do utilizador (plt.USER_CREDENTIAL, ADR-PLT-04): PIN de bordo e de supervisor do POS
/// e indicação do segundo fator ativo. Só o próprio utilizador as altera (o administrador apenas repõe o 2FA).
/// </summary>
[UseCase("UC-PLT-14")]
[Owns(typeof(UserCredential))]
public sealed class CredentialService(HortoGestDbContext db) : OwnerService(db)
{
    public async Task SetPinAsync(Guid userId, string pin, CancellationToken ct = default)
    {
        var hash = PosPin.Hash(pin);
        var c = await CredentialAsync(userId, ct);
        c.UcrPinHash = hash;
        c.UcrChangedAt = DateTime.UtcNow;
        await SaveAsync(ct);
    }

    public async Task SetPinHashAsync(Guid userId, string hash, CancellationToken ct = default)
    {
        var c = await CredentialAsync(userId, ct);
        c.UcrPinHash = hash;
        c.UcrChangedAt = DateTime.UtcNow;
        await SaveAsync(ct);
    }

    public async Task SetTwoFactorAsync(Guid userId, bool enabled, CancellationToken ct = default)
    {
        var c = await CredentialAsync(userId, ct);
        if (c.UcrTwoFactorEnabled == enabled && Db.Entry(c).State != EntityState.Added)
            return;
        c.UcrTwoFactorEnabled = enabled;
        c.UcrChangedAt = DateTime.UtcNow;
        await SaveAsync(ct);
    }

    public Task<bool> HasPinAsync(Guid userId, CancellationToken ct = default) =>
        Db.UserCredential.AnyAsync(c => c.UcrUsrId == userId && c.UcrPinHash != null, ct);

    private async Task<UserCredential> CredentialAsync(Guid userId, CancellationToken ct) =>
        await Db.UserCredential.FirstOrDefaultAsync(c => c.UcrUsrId == userId, ct)
        ?? Db.UserCredential.Add(
            new UserCredential { UcrUsrId = userId, UcrChangedAt = DateTime.UtcNow }
        ).Entity;
}
