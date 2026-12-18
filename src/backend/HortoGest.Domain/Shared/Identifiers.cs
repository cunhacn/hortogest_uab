/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.RegularExpressions;

namespace HortoGest.Domain.Shared;

/// <summary>Validação de identificadores segundo normas públicas.</summary>
public static partial class Identifiers
{
    /// <summary>IMO: 7 dígitos, pesos 7..2, dígito de controlo = último dígito da soma.</summary>
    public static bool IsValidImo(string? value)
    {
        if (value is null)
            return false;
        var s = ImoPrefix().Replace(value, "");
        if (!SevenDigits().IsMatch(s))
            return false;
        var sum = 0;
        for (var i = 0; i < 6; i++)
            sum += (s[i] - '0') * (7 - i);
        return sum % 10 == s[6] - '0';
    }

    /// <summary>IBAN: ISO 13616, verificação mod 97-10 (ISO 7064). Em Angola tem 25 caracteres.</summary>
    public static bool IsValidIban(string? value)
    {
        if (value is null)
            return false;
        var s = value.Replace(" ", "").ToUpperInvariant();
        if (!IbanShape().IsMatch(s))
            return false;
        if (s.StartsWith("AO", StringComparison.Ordinal) && s.Length != 25)
            return false;
        var rearranged = s[4..] + s[..4];
        var rem = 0;
        foreach (var ch in rearranged)
        {
            var digits = char.IsLetter(ch) ? (ch - 55).ToString() : ch.ToString();
            foreach (var d in digits)
                rem = (rem * 10 + (d - '0')) % 97;
        }
        return rem == 1;
    }

    public static bool IsE164(string? phone) => phone is not null && E164().IsMatch(phone);

    [GeneratedRegex(@"^IMO\s*", RegexOptions.IgnoreCase)]
    private static partial Regex ImoPrefix();

    [GeneratedRegex(@"^\d{7}$")]
    private static partial Regex SevenDigits();

    [GeneratedRegex(@"^[A-Z]{2}\d{2}[A-Z0-9]{11,30}$")]
    private static partial Regex IbanShape();

    [GeneratedRegex(@"^\+[1-9]\d{6,14}$")]
    private static partial Regex E164();
}
