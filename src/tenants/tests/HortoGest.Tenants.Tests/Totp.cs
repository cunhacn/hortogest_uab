/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Security.Cryptography;
using System.Text;

namespace HortoGest.Tenants.Tests;

public static class Totp
{
    public static string Code(string base32, DateTimeOffset? at = null)
    {
        const string A = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bits = new StringBuilder();
        foreach (var ch in base32.Trim().TrimEnd('=').ToUpperInvariant())
            bits.Append(Convert.ToString(A.IndexOf(ch), 2).PadLeft(5, '0'));
        var key = Enumerable
            .Range(0, bits.Length / 8)
            .Select(i => Convert.ToByte(bits.ToString(i * 8, 8), 2))
            .ToArray();
        var msg = BitConverter.GetBytes((at ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds() / 30);
        if (BitConverter.IsLittleEndian)
            Array.Reverse(msg);
        var h = HMACSHA1.HashData(key, msg);
        var o = h[^1] & 0xF;
        return (
            (((h[o] & 0x7F) << 24) | (h[o + 1] << 16) | (h[o + 2] << 8) | h[o + 3]) % 1_000_000
        ).ToString("D6");
    }
}
