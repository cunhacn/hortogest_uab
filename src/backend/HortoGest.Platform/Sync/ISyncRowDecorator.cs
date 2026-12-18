/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;
using HortoGest.Infrastructure.Data;

namespace HortoGest.Platform.Sync;

/// <summary>
/// Compatibilidade do protocolo v1 (ADR-054): acrescenta às linhas enviadas aos dispositivos os campos que deixaram de
/// existir na tabela e passaram a ser derivados (ex.: fis_status e a partida efetiva na pesca, o número e a assinatura no
/// documento de venda). Os dispositivos com o protocolo v2 leem as tabelas de factos.
/// </summary>
public interface ISyncRowDecorator
{
    string Table { get; }
    Task DecorateAsync(HortoGestDbContext db, IReadOnlyList<JsonObject> rows, CancellationToken ct);
}
