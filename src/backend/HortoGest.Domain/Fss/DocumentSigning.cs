/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace HortoGest.Domain.Fss;

/// <summary>
/// Integridade dos documentos fiscais (FSSR-004/005): JSON canónico, cadeia SHA-256 (igual à do POS, ver
/// src/domain-ts/src/fss/invoicing.ts), assinatura JWS compacta RS256 (RFC 7515/7518) e conteúdo do código QR.
/// </summary>
public static class DocumentSigning
{
    /// <summary>Serialização idêntica ao JSON.stringify do POS: camelCase, sem espaços, sem escapes de acentos.</summary>
    public static readonly JsonSerializerOptions Canonical = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = false,
    };

    public static string Money(long cents)
    {
        var a = Math.Abs(cents);
        return $"{(cents < 0 ? "-" : "")}{a / 100}.{a % 100:D2}";
    }

    public static SignableDocument Signable(
        string documentNo,
        string taxpayerTaxId,
        string docType,
        DateOnly date,
        string? customerTaxId,
        string? customerCountry,
        string customerName,
        DocumentTotals totals,
        string genericTaxId = "999999999"
    ) =>
        new(
            documentNo,
            taxpayerTaxId,
            docType,
            date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            string.IsNullOrWhiteSpace(customerTaxId) ? genericTaxId : customerTaxId,
            customerCountry ?? "AO",
            customerName,
            new SignableTotals(
                Money(totals.TaxPayable),
                Money(totals.NetTotal),
                Money(totals.GrossTotal)
            )
        );

    public static string CanonicalJson(SignableDocument d) =>
        JsonSerializer.Serialize(d, Canonical);

    /// <summary>SHA-256 (hex minúsculo) de "hashAnterior|json" — a cadeia é por série (o primeiro documento usa "").</summary>
    public static string ChainHash(string previousHash, SignableDocument d) =>
        Convert.ToHexStringLower(
            SHA256.HashData(Encoding.UTF8.GetBytes(previousHash + "|" + CanonicalJson(d)))
        );

    public static string Base64Url(ReadOnlySpan<byte> b) =>
        Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>JWS compacto RS256 sobre o JSON canónico (cabeçalho {"alg":"RS256","typ":"JWT"}).</summary>
    public static string SignJws(string payloadJson, RSA key)
    {
        var header = Base64Url("""{"alg":"RS256","typ":"JWT"}"""u8);
        var payload = Base64Url(Encoding.UTF8.GetBytes(payloadJson));
        var signingInput = $"{header}.{payload}";
        var sig = key.SignData(
            Encoding.ASCII.GetBytes(signingInput),
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1
        );
        return $"{signingInput}.{Base64Url(sig)}";
    }

    public static bool VerifyJws(string jws, RSA publicKey)
    {
        var parts = jws.Split('.');
        if (parts.Length != 3)
            return false;
        var sig = Convert.FromBase64String(Pad(parts[2].Replace('-', '+').Replace('_', '/')));
        return publicKey.VerifyData(
            Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}"),
            sig,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1
        );
    }

    public static string PayloadOf(string jws) =>
        Encoding.UTF8.GetString(
            Convert.FromBase64String(Pad(jws.Split('.')[1].Replace('-', '+').Replace('_', '/')))
        );

    private static string Pad(string s) => s.PadRight(s.Length + (4 - s.Length % 4) % 4, '=');

    /// <summary>
    /// Conteúdo do QR impresso no documento: emitente, documento, data, total e os 4 primeiros carateres da assinatura
    /// (ou do hash, em contingência). O formato definitivo segue o anexo técnico da AGT (a confirmar na homologação).
    /// </summary>
    public static string QrPayload(SignableDocument d, string signatureOrHash, bool contingency) =>
        string.Join(
            "*",
            $"A:{d.TaxRegistrationNumber}",
            $"B:{d.CustomerTaxID}",
            $"C:{d.DocumentType}",
            $"D:{d.DocumentNo}",
            $"E:{d.DocumentDate}",
            $"F:{d.DocumentTotals.GrossTotal}",
            $"G:{d.DocumentTotals.TaxPayable}",
            $"H:{ShortSignature(signatureOrHash)}",
            $"I:{(contingency ? "C" : "N")}"
        );

    /// <summary>Carateres de controlo impressos no talão (1.º, 11.º, 21.º e 31.º da assinatura, à semelhança do regime europeu).</summary>
    public static string ShortSignature(string s)
    {
        var tail = s.Contains('.') ? s[(s.LastIndexOf('.') + 1)..] : s;
        return new string(
            new[] { 0, 10, 20, 30 }.Where(i => i < tail.Length).Select(i => tail[i]).ToArray()
        );
    }
}
