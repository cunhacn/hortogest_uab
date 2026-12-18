/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Platform.Sync.Contracts;

namespace HortoGest.Platform.Sync;

/// <summary>
/// Processamento completo de uma mutação por um módulo (ex.: documento fiscal com linhas e pagamento num só envio).
/// Usado quando a escrita genérica linha-a-linha não chega; deve ser idempotente pela chave da mutação.
/// </summary>
public interface ISyncCommandHandler
{
    string DeviceType { get; }
    string Table { get; }
    Task<MutationResult> HandleAsync(Device device, SyncMutation mutation, CancellationToken ct);
}
