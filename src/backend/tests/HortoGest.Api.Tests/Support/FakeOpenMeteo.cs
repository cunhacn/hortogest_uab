/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace HortoGest.Api.Tests.Support;

/// <summary>Open-Meteo falsa: 72 h de previsão com vento forte (Beaufort 7) entre as 12h e as 18h do 2.º dia.</summary>
public sealed class FakeOpenMeteo : HttpMessageHandler
{
    public static int Calls;

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken ct
    )
    {
        Interlocked.Increment(ref Calls);
        var start = DateTime.UtcNow.Date;
        var hours = Enumerable.Range(0, 72).Select(h => start.AddHours(h)).ToList();
        var times = new JsonArray(
            hours.Select(h => (JsonNode)h.ToString("yyyy-MM-dd'T'HH:mm")).ToArray()
        );
        bool storm(DateTime h) => h >= start.AddHours(36) && h < start.AddHours(42);
        JsonArray Arr(Func<DateTime, double> f) =>
            new(hours.Select(h => (JsonNode)JsonValue.Create(f(h))).ToArray());
        var hourly = request.RequestUri!.Host.StartsWith("marine")
            ? new JsonObject
            {
                ["time"] = times,
                ["wave_height"] = Arr(h => storm(h) ? 3.2 : 1.1),
                ["wave_direction"] = Arr(_ => 210),
                ["wave_period"] = Arr(_ => 9),
                ["swell_wave_height"] = Arr(_ => 0.8),
                ["ocean_current_velocity"] = Arr(_ => 0.9),
                ["ocean_current_direction"] = Arr(_ => 200),
                ["sea_level_height_msl"] = Arr(h => Math.Round(Math.Sin(h.Hour / 2.0), 2)),
                ["sea_surface_temperature"] = Arr(_ => 24.1),
            }
            : new JsonObject
            {
                ["time"] = times.DeepClone(),
                ["wind_speed_10m"] = Arr(h => storm(h) ? 30 : 8),
                ["wind_gusts_10m"] = Arr(h => storm(h) ? 40 : 12),
                ["wind_direction_10m"] = Arr(_ => 190),
                ["precipitation"] = Arr(_ => 0),
                ["pressure_msl"] = Arr(_ => 1013),
                ["temperature_2m"] = Arr(_ => 26),
            };
        var body = new JsonObject
        {
            ["latitude"] = -8.6,
            ["longitude"] = 13.1,
            ["hourly"] = hourly,
        }.ToJsonString();
        return Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            }
        );
    }
}
