/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Globalization;
using System.Text.Json;

namespace HortoGest.Modules.Fps.Clients;

/// <summary>
/// Cliente Open-Meteo (Marine + Weather APIs, ADR-013). Variáveis horárias: vento, rajada, direção, ondas, swell, correntes,
/// nível do mar com maré, temperatura da água. Atribuição obrigatória: "Weather data by Open-Meteo.com (DWD, MeteoFrance)".
/// </summary>
public sealed class OpenMeteoClient(HttpClient http)
{
    public sealed record HourlyPoint(
        DateTime ValidAt,
        decimal? WindKn,
        decimal? GustKn,
        short? WindDir,
        decimal? WaveM,
        decimal? WavePeriodS,
        short? WaveDir,
        decimal? SwellM,
        decimal? CurrentKn,
        short? CurrentDir,
        decimal? SeaLevelM,
        decimal? SeaTempC,
        decimal? PrecipMm,
        decimal? PressureHpa,
        decimal? AirTempC
    );

    public string MarineUrl { get; set; } = "https://marine-api.open-meteo.com/v1/marine";
    public string WeatherUrl { get; set; } = "https://api.open-meteo.com/v1/forecast";
    public string? ApiKey { get; set; }

    public async Task<List<HourlyPoint>> ForecastAsync(
        decimal lat,
        decimal lon,
        int days,
        CancellationToken ct
    )
    {
        string Q(decimal v) => v.ToString(CultureInfo.InvariantCulture);
        var key = ApiKey is { Length: > 0 } ? $"&apikey={ApiKey}" : "";
        var marine = await GetAsync(
            $"{MarineUrl}?latitude={Q(lat)}&longitude={Q(lon)}&forecast_days={days}&timezone=UTC&hourly=wave_height,wave_direction,wave_period,swell_wave_height,ocean_current_velocity,ocean_current_direction,sea_level_height_msl,sea_surface_temperature{key}",
            ct
        );
        var weather = await GetAsync(
            $"{WeatherUrl}?latitude={Q(lat)}&longitude={Q(lon)}&forecast_days={days}&timezone=UTC&wind_speed_unit=kn&hourly=wind_speed_10m,wind_gusts_10m,wind_direction_10m,precipitation,pressure_msl,temperature_2m{key}",
            ct
        );
        var times = marine
            .GetProperty("hourly")
            .GetProperty("time")
            .EnumerateArray()
            .Select(t =>
                DateTime.SpecifyKind(
                    DateTime.Parse(t.GetString()!, CultureInfo.InvariantCulture),
                    DateTimeKind.Utc
                )
            )
            .ToList();
        var wtimes = weather
            .GetProperty("hourly")
            .GetProperty("time")
            .EnumerateArray()
            .Select(t => t.GetString())
            .ToList();
        decimal? M(string name, int i) => Num(marine, name, i);
        decimal? W(string name, int i) => Num(weather, name, i);
        var list = new List<HourlyPoint>();
        for (var i = 0; i < times.Count; i++)
        {
            var wi = wtimes.IndexOf(
                marine.GetProperty("hourly").GetProperty("time")[i].GetString()
            );
            decimal? current = M("ocean_current_velocity", i) is { } kmh
                ? Math.Round(kmh / 1.852m, 2)
                : null; // a API devolve km/h
            list.Add(
                new HourlyPoint(
                    times[i],
                    wi >= 0 ? W("wind_speed_10m", wi) : null,
                    wi >= 0 ? W("wind_gusts_10m", wi) : null,
                    wi >= 0 ? (short?)W("wind_direction_10m", wi) : null,
                    M("wave_height", i),
                    M("wave_period", i),
                    (short?)M("wave_direction", i),
                    M("swell_wave_height", i),
                    current,
                    (short?)M("ocean_current_direction", i),
                    M("sea_level_height_msl", i),
                    M("sea_surface_temperature", i),
                    wi >= 0 ? W("precipitation", wi) : null,
                    wi >= 0 ? W("pressure_msl", wi) : null,
                    wi >= 0 ? W("temperature_2m", wi) : null
                )
            );
        }
        return list;
    }

    private async Task<JsonElement> GetAsync(string url, CancellationToken ct)
    {
        using var res = await http.GetAsync(url, ct);
        res.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct)).RootElement.Clone();
    }

    private static decimal? Num(JsonElement root, string name, int i) =>
        root.GetProperty("hourly").TryGetProperty(name, out var arr)
        && i < arr.GetArrayLength()
        && arr[i].ValueKind == JsonValueKind.Number
            ? arr[i].GetDecimal()
            : null;
}
