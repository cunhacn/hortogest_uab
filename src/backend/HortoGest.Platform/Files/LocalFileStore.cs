/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using Microsoft.Extensions.Configuration;

namespace HortoGest.Platform.Files;

/// <summary>Ficheiros de cada empresa num subdiretório próprio (&lt;root&gt;/&lt;código da empresa&gt;/...) — isolamento físico (ADR-023).</summary>
public sealed class LocalFileStore(
    IConfiguration config,
    Infrastructure.Tenancy.ITenantContext tenant
) : IFileStore
{
    private readonly string _root = Path.Combine(
        config["HortoGest:Storage:Root"] is { Length: > 0 } r
            ? r
            : Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "HortoGest",
                "storage"
            ),
        (tenant.Tenant ?? throw new Infrastructure.Tenancy.TenantRequiredException()).Code
    );

    private string PathOf(string key)
    {
        var full = Path.GetFullPath(Path.Combine(_root, key));
        if (!full.StartsWith(Path.GetFullPath(_root), StringComparison.Ordinal))
            throw new InvalidOperationException("Chave de armazenamento inválida.");
        return full;
    }

    public async Task SaveAsync(string key, byte[] bytes, CancellationToken ct)
    {
        var p = PathOf(key);
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        await File.WriteAllBytesAsync(p, bytes, ct);
    }

    public async Task<byte[]?> ReadAsync(string key, CancellationToken ct)
    {
        var p = PathOf(key);
        return File.Exists(p) ? await File.ReadAllBytesAsync(p, ct) : null;
    }
}
