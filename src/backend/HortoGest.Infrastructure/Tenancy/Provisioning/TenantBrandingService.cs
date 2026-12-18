/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.RegularExpressions;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Infrastructure.Tenancy.Catalog;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Infrastructure.Tenancy.Provisioning;

/// <summary>UC-CAT-04 — logótipo e cor principal da empresa (cat.COMPANY_BRANDING, PLT-RF-014).</summary>
[UseCase("UC-CAT-04")]
[Owns(typeof(CompanyBranding))]
public sealed partial class TenantBrandingService(
    IDbContextFactory<CatalogDbContext> catalog,
    TenantStore store
)
{
    public const int MaxLogoBytes = 512 * 1024;
    public static readonly string[] LogoTypes =
    [
        "image/png",
        "image/svg+xml",
        "image/jpeg",
        "image/webp",
    ];

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex ColorRx();

    public static void CheckColor(string? color)
    {
        if (color is { Length: > 0 } c && !ColorRx().IsMatch(c))
            throw new ProvisioningException("CATR-001", "Cor inválida (#RRGGBB).");
    }

    public async Task SetColorAsync(
        int tenantId,
        string? color,
        Guid? by,
        CancellationToken ct = default
    )
    {
        CheckColor(color);
        await using var db = await catalog.CreateDbContextAsync(ct);
        var b = await BrandingAsync(db, tenantId, by, ct);
        b.TbrPrimaryColor = string.IsNullOrWhiteSpace(color) ? null : color;
        b.TbrUpdatedBy = by;
        await db.SaveAsOwnerAsync(GetType(), ct);
        await TenantEvents.AddAsync(db, tenantId, by, "COLOR", new { color }, ct);
        store.Invalidate();
    }

    /// <summary>Logótipo: PNG/JPEG/WebP reconhecidos pelos primeiros bytes, ou SVG sem scripts; até 512 KB. Nulo remove.</summary>
    public async Task SetLogoAsync(
        int tenantId,
        byte[]? bytes,
        Guid? by,
        CancellationToken ct = default
    )
    {
        string? mime = null;
        if (bytes is not null)
        {
            if (bytes.Length == 0 || bytes.Length > MaxLogoBytes)
                throw new ProvisioningException("CATR-006", "O logótipo tem de ter até 512 KB.");
            mime = SniffLogo(bytes)
                ?? throw new ProvisioningException(
                    "CATR-006",
                    "Formato não suportado: use PNG, SVG, JPEG ou WebP."
                );
        }
        await using var db = await catalog.CreateDbContextAsync(ct);
        var b = await BrandingAsync(db, tenantId, by, ct);
        b.TbrLogo = bytes;
        b.TbrLogoMime = mime;
        b.TbrLogoUpdatedAt = DateTime.UtcNow;
        b.TbrUpdatedBy = by;
        await db.SaveAsOwnerAsync(GetType(), ct);
        await TenantEvents.AddAsync(
            db,
            tenantId,
            by,
            "LOGO",
            new { mime, size = bytes?.Length },
            ct
        );
        store.Invalidate();
    }

    private static async Task<CompanyBranding> BrandingAsync(
        CatalogDbContext db,
        int tenantId,
        Guid? by,
        CancellationToken ct
    )
    {
        if (!await db.Tenant.AnyAsync(t => t.TntId == tenantId, ct))
            throw new ProvisioningException("CATR-005", "Empresa inexistente.");
        return await db.CompanyBranding.FirstOrDefaultAsync(b => b.TbrTntId == tenantId, ct)
            ?? db.CompanyBranding.Add(
                new CompanyBranding { TbrTntId = tenantId, TbrCreatedBy = by }
            ).Entity;
    }

    public static string? SniffLogo(byte[] b)
    {
        if (b.Length > 4 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47)
            return "image/png";
        if (b.Length > 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF)
            return "image/jpeg";
        if (
            b.Length > 12
            && b[0] == 0x52
            && b[1] == 0x49
            && b[2] == 0x46
            && b[3] == 0x46
            && b[8] == 0x57
            && b[9] == 0x45
            && b[10] == 0x42
            && b[11] == 0x50
        )
            return "image/webp";
        var head = System
            .Text.Encoding.UTF8.GetString(b, 0, Math.Min(b.Length, 4096))
            .TrimStart('﻿', ' ', '\r', '\n', '\t');
        if (
            (
                head.StartsWith("<svg", StringComparison.OrdinalIgnoreCase)
                || head.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase)
            ) && head.Contains("<svg", StringComparison.OrdinalIgnoreCase)
        )
        {
            var all = System.Text.Encoding.UTF8.GetString(b);
            // SVG com scripts, handlers ou referências externas é recusado (XSS)
            if (
                Regex.IsMatch(
                    all,
                    @"<script|\son\w+\s*=|javascript:|<foreignObject|xlink:href\s*=\s*[""']https?:",
                    RegexOptions.IgnoreCase
                )
            )
                return null;
            return "image/svg+xml";
        }
        return null;
    }
}
