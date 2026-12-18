/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Security.Cryptography;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Platform.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Platform.Files;

/// <summary>Carregamento e descarga de anexos (comprovativos de despesas, certificados, fotografias).</summary>
public static class AttachmentEndpoints
{
    /// <summary>Tipos aceites, reconhecidos pelos primeiros bytes (não pela extensão declarada).</summary>
    private static readonly (string Mime, byte[] Magic)[] Allowed =
    [
        ("image/jpeg", [0xFF, 0xD8, 0xFF]), ("image/png", [0x89, 0x50, 0x4E, 0x47]), ("application/pdf", [0x25, 0x50, 0x44, 0x46]),
        ("image/webp", [0x52, 0x49, 0x46, 0x46]),
    ];
    public const int MaxBytes = 5 * 1024 * 1024;

    public static string? Sniff(ReadOnlySpan<byte> head)
    {
        foreach (var (mime, magic) in Allowed)
            if (head.Length >= magic.Length && head[..magic.Length].SequenceEqual(magic))
                return mime == "image/webp" && (head.Length < 12 || !head.Slice(8, 4).SequenceEqual("WEBP"u8)) ? null : mime;
        return null;
    }

    public static void MapAttachments(this IEndpointRouteBuilder app)
    {
        var g = app.MapApiGroup("/plt/attachments", "Anexos");
        g.MapPost("/", async (IFormFile file, [Microsoft.AspNetCore.Mvc.FromForm] string? category, [Microsoft.AspNetCore.Mvc.FromForm] string? entity, [Microsoft.AspNetCore.Mvc.FromForm] string? key,
            HortoGestDbContext db, IFileStore store, CancellationToken ct) =>
        {
            var cat = string.IsNullOrWhiteSpace(category) ? "OTHER" : category.ToUpperInvariant();
            // categoria: regra PLT-RF-010 (AttachmentRules); tamanho e formato do ficheiro: segurança da plataforma
            if (file.Length is 0 or > MaxBytes) return Problems.Rule("EMS-RN-004", $"O ficheiro tem de ter entre 1 byte e {MaxBytes / 1024 / 1024} MB.");
            await using var ms = new MemoryStream();
            await file.CopyToAsync(ms, ct);
            var bytes = ms.ToArray();
            var mime = Sniff(bytes.AsSpan(0, Math.Min(16, bytes.Length)));
            if (mime is null) return Problems.Rule("PLT-RF-010", "Formato não suportado (use JPEG, PNG, WebP ou PDF).");
            var uid = Guid.CreateVersion7();
            var storageKey = $"{cat.ToLowerInvariant()}/{DateTime.UtcNow:yyyy/MM}/{uid:N}";
            await store.SaveAsync(storageKey, bytes, ct);
            var att = new Attachment
            {
                AttUid = uid, AttEntityName = string.IsNullOrWhiteSpace(entity) ? "PENDING" : entity.ToUpperInvariant(), AttEntityKey = key ?? "", AttCategory = cat,
                AttFileName = Path.GetFileName(file.FileName ?? "ficheiro"), AttMimeType = mime, AttSizeBytes = bytes.Length,
                AttSha256 = Convert.ToHexStringLower(SHA256.HashData(bytes)), AttStorageKey = storageKey, AttUploadStatus = "STORED",
            };
            db.Attachment.Add(att);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/v1/plt/attachments/{uid}", new { uid, mimeType = mime, sizeBytes = bytes.Length, sha256 = att.AttSha256, fileName = att.AttFileName });
        }).DisableAntiforgery();
        g.MapGet("/{uid:guid}", async (Guid uid, HortoGestDbContext db, IFileStore store, CancellationToken ct) =>
        {
            var a = await db.Attachment.AsNoTracking().FirstOrDefaultAsync(x => x.AttUid == uid, ct);
            if (a is null) return Problems.NotFound("Anexo");
            var bytes = await store.ReadAsync(a.AttStorageKey, ct);
            return bytes is null ? Problems.NotFound("Ficheiro") : Results.File(bytes, a.AttMimeType, a.AttFileName, enableRangeProcessing: false);
        });
    }
}
