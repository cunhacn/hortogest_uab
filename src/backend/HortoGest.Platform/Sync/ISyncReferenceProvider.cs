/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Platform.Sync;

/// <summary>Fornece dados de referência (tabelas de apoio, parâmetros) para um tipo de dispositivo.</summary>
public interface ISyncReferenceProvider
{
    string DeviceType { get; }
    Task<Dictionary<string, object>> GetAsync(
        HortoGestDbContext db,
        Device device,
        CancellationToken ct
    );
}
