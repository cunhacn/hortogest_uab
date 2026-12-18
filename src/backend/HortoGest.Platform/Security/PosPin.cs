/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Security.Cryptography;

namespace HortoGest.Platform.Security;

/// <summary>
/// PIN de operador/supervisor do POS (FSS-RN-004, FSSR-006): PBKDF2-HMAC-SHA256, formato
/// "pbkdf2-sha256$iterações$salt(base64)$hash(base64)". O mesmo formato é verificado offline no POS
/// (src/shared/core/pin.ts), por isso o número de iterações é moderado para dispositivos Android de gama baixa.
/// </summary>
public static class PosPin
{
    public const int Iterations = 20_000;

    public static string Hash(string pin)
    {
        if (pin is null || pin.Length is < 4 or > 8 || !pin.All(char.IsAsciiDigit))
            throw new ArgumentException("O PIN tem de ter 4 a 8 algarismos.");
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(pin, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return $"pbkdf2-sha256${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string pin, string? stored)
    {
        if (string.IsNullOrEmpty(stored) || string.IsNullOrEmpty(pin))
            return false;
        var p = stored.Split('$');
        if (p.Length != 4 || p[0] != "pbkdf2-sha256" || !int.TryParse(p[1], out var it))
            return false;
        var expected = Convert.FromBase64String(p[3]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(
            pin,
            Convert.FromBase64String(p[2]),
            it,
            HashAlgorithmName.SHA256,
            expected.Length
        );
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
