/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Security.Cryptography;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace HortoGest.Modules.Fss.Signing;

/// <summary>
/// Implementação baseada em ficheiros PEM (desenvolvimento/homologação). Cria chaves RSA-2048 se não existirem e
/// <c>HortoGest:Signing:AllowGenerate</c> estiver ativo; regista a chave pública em fss.SIGNING_KEY da empresa.
/// A chave do contribuinte é de cada empresa (subdiretório com o código da empresa); a do produtor de software é única.
/// </summary>
public sealed class FileSigningKeyProvider(
    IConfiguration config,
    Infrastructure.Tenancy.ITenantContext tenant,
    ILogger<FileSigningKeyProvider> log,
    FileSigningKeyProvider.KeyCache cache
) : ISigningKeyProvider
{
    public const string Taxpayer = "TAXPAYER_DOCUMENT",
        Software = "SOFTWARE_PRODUCER";

    /// <summary>Cache partilhada (singleton) das chaves carregadas, por empresa e finalidade.</summary>
    public sealed class KeyCache
    {
        public readonly Dictionary<string, SigningMaterial> Items = [];
        public readonly SemaphoreSlim Lock = new(1, 1);
    }

    public async Task<SigningMaterial> GetAsync(string purpose, CancellationToken ct = default)
    {
        var code = (
            tenant.Tenant ?? throw new Infrastructure.Tenancy.TenantRequiredException()
        ).Code;
        var cacheKey = $"{code}/{purpose}";
        if (cache.Items.TryGetValue(cacheKey, out var m))
            return m;
        await cache.Lock.WaitAsync(ct);
        try
        {
            if (cache.Items.TryGetValue(cacheKey, out m))
                return m;
            var root = config["HortoGest:Signing:KeyDirectory"] is { Length: > 0 } kd
                ? kd
                : Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "HortoGest",
                    "keys"
                );
            var dir = purpose == Software ? root : Path.Combine(root, code);
            var file = Path.Combine(dir, $"{purpose.ToLowerInvariant()}-v1.pem");
            var rsa = RSA.Create();
            if (File.Exists(file))
                rsa.ImportFromPem(await File.ReadAllTextAsync(file, ct));
            else
            {
                if (!config.GetValue("HortoGest:Signing:AllowGenerate", false))
                    throw new InvalidOperationException(
                        $"Chave de assinatura {purpose} em falta ({file})."
                    );
                rsa.KeySize = 2048;
                Directory.CreateDirectory(dir);
                await File.WriteAllTextAsync(file, rsa.ExportPkcs8PrivateKeyPem(), ct);
                log.LogWarning(
                    "Gerada chave de assinatura de desenvolvimento {Purpose} em {File}",
                    purpose,
                    file
                );
            }
            var pub = rsa.ExportSubjectPublicKeyInfoPem();
            {
                await using var db = new HortoGestDbContext(
                    new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<HortoGestDbContext>()
                        .UseTarget(tenant.Database)
                        .Options
                );
                var row = await db.SigningKey.FirstOrDefaultAsync(
                    k => k.SgkPurpose == purpose && k.SgkKeyVersion == 1,
                    ct
                );
                if (row is null)
                {
                    db.SigningKey.Add(
                        new SigningKey
                        {
                            SgkPurpose = purpose,
                            SgkKeyVersion = 1,
                            SgkPublicKeyPem = pub,
                            SgkVaultKeyRef = $"file:{Path.GetFileName(file)}",
                            SgkValidFrom = DateTime.UtcNow,
                        }
                    );
                    await db.SaveChangesAsync(ct);
                }
            }
            return cache.Items[cacheKey] = new SigningMaterial(rsa, 1, pub);
        }
        finally
        {
            cache.Lock.Release();
        }
    }
}
