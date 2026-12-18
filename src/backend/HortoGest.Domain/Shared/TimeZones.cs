/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Shared;

/// <summary>
/// Resolução de fusos horários independente do sistema operativo. Os projetos correm com InvariantGlobalization (sem ICU):
/// no Windows o ID IANA "Africa/Luanda" não é encontrado e a conversão IANA→Windows também não está disponível. Tenta-se,
/// por esta ordem: o ID tal como indicado, o ID Windows equivalente (tabela CLDR das zonas usadas) e, por fim, um fuso fixo
/// para as zonas sem hora de verão (Angola é UTC+1 todo o ano).
/// </summary>
public static class TimeZones
{
    private static readonly Dictionary<string, (string Windows, TimeSpan Offset)> Known = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ["Africa/Luanda"] = ("W. Central Africa Standard Time", TimeSpan.FromHours(1)),
        ["Africa/Lagos"] = ("W. Central Africa Standard Time", TimeSpan.FromHours(1)),
        ["Africa/Maputo"] = ("South Africa Standard Time", TimeSpan.FromHours(2)),
        ["UTC"] = ("UTC", TimeSpan.Zero),
    };

    public static TimeZoneInfo Find(string? id)
    {
        id = string.IsNullOrWhiteSpace(id) ? "Africa/Luanda" : id.Trim();
        if (TryFind(id, out var tz))
            return tz;
        if (Known.TryGetValue(id, out var k))
        {
            if (TryFind(k.Windows, out tz))
                return tz;
            return TimeZoneInfo.CreateCustomTimeZone(id, k.Offset, id, id);
        }
        // IANA → Windows (só com ICU) e Windows → IANA
        if (TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out var win) && TryFind(win, out tz))
            return tz;
        if (TimeZoneInfo.TryConvertWindowsIdToIanaId(id, out var iana) && TryFind(iana, out tz))
            return tz;
        throw new TimeZoneNotFoundException(
            $"Fuso horário desconhecido: {id}. Use um ID IANA (ex.: Africa/Luanda) ou Windows."
        );
    }

    private static bool TryFind(string id, out TimeZoneInfo tz)
    {
        try
        {
            tz = TimeZoneInfo.FindSystemTimeZoneById(id);
            return true;
        }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            tz = null!;
            return false;
        }
    }
}
