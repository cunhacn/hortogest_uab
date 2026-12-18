/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Security.Cryptography;
using System.Text;

namespace HortoGest.Api.Tests.Support;

/// <summary>TOTP RFC 6238 (SHA-1, 30 s, 6 dígitos) — o mesmo algoritmo das aplicações autenticadoras.</summary>
public static class Totp
{
    public static string Code(string base32, DateTimeOffset? at = null)
    {
        var key = Base32(base32);
        var counter = (at ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds() / 30;
        var msg = BitConverter.GetBytes(counter);
        if (BitConverter.IsLittleEndian)
            Array.Reverse(msg);
        var h = HMACSHA1.HashData(key, msg);
        var o = h[^1] & 0xF;
        var bin = ((h[o] & 0x7F) << 24) | (h[o + 1] << 16) | (h[o + 2] << 8) | h[o + 3];
        return (bin % 1_000_000).ToString("D6");
    }

    private static byte[] Base32(string s)
    {
        const string A = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bits = new StringBuilder();
        foreach (var ch in s.Trim().TrimEnd('=').ToUpperInvariant().Replace(" ", ""))
            bits.Append(Convert.ToString(A.IndexOf(ch), 2).PadLeft(5, '0'));
        return Enumerable
            .Range(0, bits.Length / 8)
            .Select(i => Convert.ToByte(bits.ToString(i * 8, 8), 2))
            .ToArray();
    }
}
