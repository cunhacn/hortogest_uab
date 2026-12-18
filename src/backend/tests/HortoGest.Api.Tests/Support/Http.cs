/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Net;
using System.Text.Json.Nodes;

namespace HortoGest.Api.Tests.Support;

public static class Http
{
    public static async Task<JsonNode> Json(
        this HttpResponseMessage r,
        HttpStatusCode expected = HttpStatusCode.OK
    )
    {
        var body = await r.Content.ReadAsStringAsync();
        var ok =
            r.StatusCode == expected || (expected == HttpStatusCode.OK && r.IsSuccessStatusCode);
        Assert.True(ok, $"Esperado {(int)expected}, obtido {(int)r.StatusCode}: {body}");
        return body.Length == 0 ? new JsonObject() : JsonNode.Parse(body)!;
    }

    public static void Applied(JsonNode? r) =>
        Assert.True(r!["status"]!.GetValue<string>() == "APPLIED", r.ToJsonString());

    public static IEnumerable<string> RuleIds(this JsonNode problem) =>
        problem["violations"]?.AsArray().Select(v => v!["ruleId"]!.GetValue<string>()).ToList()
        ?? [];
}
