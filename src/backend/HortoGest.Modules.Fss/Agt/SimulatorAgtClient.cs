/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HortoGest.Modules.Fss.Agt;

/// <summary>
/// Simulador local da AGT para desenvolvimento e testes: aceita tudo, devolve requestID e, na consulta seguinte,
/// valida os documentos. Documentos cujo cliente tem NIF "000000000" são recusados (para testar rejeições).
/// </summary>
public sealed class SimulatorAgtClient : IAgtClient
{
    private readonly Dictionary<string, JsonArray> _requests = [];
    private readonly Lock _lock = new();
    public string Mode => "SIMULATOR";
    public int Submissions { get; private set; }

    public Task<AgtSubmitResult> RegisterInvoicesAsync(JsonObject request, CancellationToken ct)
    {
        var docs = request["documents"]?.AsArray() ?? [];
        if (docs.Count is 0 or > 30)
            return Task.FromResult(
                new AgtSubmitResult(
                    400,
                    null,
                    [new AgtError("E01", "numberOfEntries deve estar entre 1 e 30")],
                    "{}"
                )
            );
        var errors = new List<AgtError>();
        foreach (var d in docs)
            if (string.IsNullOrEmpty(d?["jwsDocumentSignature"]?.GetValue<string>()))
                errors.Add(
                    new("E10", "Documento sem assinatura", d?["documentNo"]?.GetValue<string>())
                );
        if (errors.Count > 0)
            return Task.FromResult(new AgtSubmitResult(422, null, errors, "{}"));
        var id = Random.Shared.NextInt64(100_000_000_000, 999_999_999_999).ToString();
        lock (_lock)
        {
            _requests[id] = (JsonArray)docs.DeepClone();
            Submissions++;
        }
        return Task.FromResult(
            new AgtSubmitResult(200, id, [], new JsonObject { ["requestID"] = id }.ToJsonString())
        );
    }

    public Task<AgtStatusResult> GetStatusAsync(JsonObject request, CancellationToken ct)
    {
        var id = request["requestID"]?.GetValue<string>() ?? "";
        JsonArray? docs;
        lock (_lock)
            _requests.TryGetValue(id, out docs);
        if (docs is null)
            return Task.FromResult(new AgtStatusResult(404, false, [], "{}"));
        var list = docs.Select(d =>
                d!["customerTaxID"]?.GetValue<string>() == "000000000"
                    ? new AgtDocumentStatus(
                        d["documentNo"]!.GetValue<string>(),
                        false,
                        [new AgtError("E40", "NIF do adquirente inválido")]
                    )
                    : new AgtDocumentStatus(d["documentNo"]!.GetValue<string>(), true, [])
            )
            .ToList();
        return Task.FromResult(
            new AgtStatusResult(200, false, list, JsonSerializer.Serialize(list))
        );
    }

    public Task<AgtSeriesResult> RequestSeriesAsync(JsonObject request, CancellationToken ct) =>
        Task.FromResult(
            new AgtSeriesResult(200, true, "Série registada (simulador).", request.ToJsonString())
        );

    /// <summary>Simulador: recusa documentos de fornecedores com NIF "000000000" (E41) e ações fora de C/R.</summary>
    public Task<AgtValidationResult> ValidateDocumentAsync(JsonObject request, CancellationToken ct)
    {
        var action = request["action"]?.GetValue<string>();
        if (action is not ("C" or "R"))
            return Task.FromResult(
                new AgtValidationResult(
                    400,
                    false,
                    [new AgtError("E02", "action deve ser C ou R")],
                    "{}"
                )
            );
        if (request["supplierTaxID"]?.GetValue<string>() is null or "000000000")
            return Task.FromResult(
                new AgtValidationResult(
                    422,
                    false,
                    [
                        new AgtError(
                            "E41",
                            "Documento do fornecedor não encontrado na AGT",
                            request["documentNo"]?.GetValue<string>()
                        ),
                    ],
                    "{}"
                )
            );
        return Task.FromResult(
            new AgtValidationResult(
                200,
                true,
                [],
                new JsonObject { ["resultCode"] = 0 }.ToJsonString()
            )
        );
    }
}
