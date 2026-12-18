/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HortoGest.Modules.Fss.Agt;

/// <summary>Cliente HTTPS para os ambientes de homologação/produção da AGT (URL em plt.EXTERNAL_API_CONFIG, códigos AGT_FE_HML/AGT_FE_PRD).</summary>
public sealed class HttpAgtClient(HttpClient http, string mode) : IAgtClient
{
    public string Mode => mode;

    public async Task<AgtSubmitResult> RegisterInvoicesAsync(
        JsonObject request,
        CancellationToken ct
    )
    {
        using var res = await http.PostAsJsonAsync("registarFactura", request, ct);
        var raw = await res.Content.ReadAsStringAsync(ct);
        var j = Parse(raw);
        return new((int)res.StatusCode, j?["requestID"]?.GetValue<string>(), Errors(j), raw);
    }

    public async Task<AgtStatusResult> GetStatusAsync(JsonObject request, CancellationToken ct)
    {
        using var res = await http.PostAsJsonAsync("obterEstado", request, ct);
        var raw = await res.Content.ReadAsStringAsync(ct);
        var j = Parse(raw);
        var code = j?["resultCode"]?.GetValue<int>() ?? -1;
        var docs = (j?["documentStatusList"]?.AsArray() ?? [])
            .Select(d => new AgtDocumentStatus(
                d!["documentNo"]!.GetValue<string>(),
                d["documentStatus"]?.GetValue<string>() == "V",
                Errors(d.AsObject())
            ))
            .ToList();
        return new((int)res.StatusCode, code is 1 or 2, docs, raw); // 1/2: em processamento (a confirmar na especificação)
    }

    public async Task<AgtSeriesResult> RequestSeriesAsync(JsonObject request, CancellationToken ct)
    {
        using var res = await http.PostAsJsonAsync("solicitarSerie", request, ct);
        var raw = await res.Content.ReadAsStringAsync(ct);
        var j = Parse(raw);
        return new(
            (int)res.StatusCode,
            res.IsSuccessStatusCode && Errors(j).Count == 0,
            j?["resultMessage"]?.GetValue<string>(),
            raw
        );
    }

    public async Task<AgtValidationResult> ValidateDocumentAsync(
        JsonObject request,
        CancellationToken ct
    )
    {
        using var res = await http.PostAsJsonAsync("validarDocumento", request, ct);
        var raw = await res.Content.ReadAsStringAsync(ct);
        var j = Parse(raw);
        var errors = Errors(j);
        return new((int)res.StatusCode, res.IsSuccessStatusCode && errors.Count == 0, errors, raw);
    }

    private static JsonObject? Parse(string raw)
    {
        try
        {
            return JsonNode.Parse(raw) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static List<AgtError> Errors(JsonObject? j) =>
        (j?["errorList"]?.AsArray() ?? [])
            .Select(e => new AgtError(
                e?["idError"]?.ToString() ?? "?",
                e?["descriptionError"]?.ToString() ?? "",
                e?["documentNo"]?.ToString()
            ))
            .ToList();
}
