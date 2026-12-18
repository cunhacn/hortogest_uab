/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using Xunit;

namespace HortoGest.Domain.Tests;

/// <summary>Fuso do Worker resolvido em Linux, macOS e Windows (InvariantGlobalization, sem ICU).</summary>
public class TimeZonesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Africa/Luanda")]
    public void Luanda_is_UTC_plus_one_all_year(string? id)
    {
        var tz = TimeZones.Find(id);
        Assert.Equal(
            TimeSpan.FromHours(1),
            tz.GetUtcOffset(new DateTime(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc))
        );
        Assert.Equal(
            TimeSpan.FromHours(1),
            tz.GetUtcOffset(new DateTime(2026, 7, 15, 12, 0, 0, DateTimeKind.Utc))
        );
    }

    [Fact]
    public void Unknown_zone_is_reported_clearly() =>
        Assert.Contains(
            "Fuso horário desconhecido",
            Assert.Throws<TimeZoneNotFoundException>(() => TimeZones.Find("Marte/Olympus")).Message
        );
}
