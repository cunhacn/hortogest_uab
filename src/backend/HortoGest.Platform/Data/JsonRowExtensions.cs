/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HortoGest.Platform.Data;

public static class JsonRowExtensions
{
    public static string? Str(this JsonObject o, string key) =>
        o.TryGetPropertyValue(key, out var n) && n is not null
            ? n.GetValueKind() == JsonValueKind.String
                ? n.GetValue<string>()
                : n.ToJsonString()
            : null;

    public static bool JsonEquals(JsonNode? a, JsonNode? b) =>
        JsonNode.DeepEquals(a, b)
        || (a is not null && b is not null && Normalize(a) == Normalize(b));

    private static string Normalize(JsonNode n)
    {
        var inv = CultureInfo.InvariantCulture;
        if (n.GetValueKind() == JsonValueKind.Number)
            return decimal.Parse(n.ToJsonString(), inv).ToString(inv);
        if (
            n.GetValueKind() == JsonValueKind.String
            && n.GetValue<string>() is { Length: >= 19 } s
            && s[4] == '-'
            && s[10] == 'T'
            && DateTimeOffset.TryParse(s, inv, DateTimeStyles.AssumeUniversal, out var d)
        )
            return d.UtcDateTime.ToString("O", inv);
        return n.ToJsonString();
    }
}
