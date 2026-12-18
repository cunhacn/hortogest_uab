/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;

namespace HortoGest.Modules.Fss.Agt;

/// <summary>
/// Serviços da Faturação Eletrónica da AGT usados pelo HortoGest (ADR-010): registarFactura (≤ 30 documentos),
/// obterEstado (resultado da validação) e solicitarSerie. Os nomes dos campos seguem a especificação técnica
/// "Faturação Eletrónica" (schemaVersion 2.0); a conformidade campo a campo é confirmada na homologação (sifphml).
/// </summary>
public interface IAgtClient
{
    string Mode { get; }
    Task<AgtSubmitResult> RegisterInvoicesAsync(JsonObject request, CancellationToken ct);
    Task<AgtStatusResult> GetStatusAsync(JsonObject request, CancellationToken ct);
    Task<AgtSeriesResult> RequestSeriesAsync(JsonObject request, CancellationToken ct);

    /// <summary>validarDocumento: o adquirente confirma (C) ou rejeita (R) uma fatura eletrónica recebida de um fornecedor (EMS-RF-010).</summary>
    Task<AgtValidationResult> ValidateDocumentAsync(JsonObject request, CancellationToken ct);
}
