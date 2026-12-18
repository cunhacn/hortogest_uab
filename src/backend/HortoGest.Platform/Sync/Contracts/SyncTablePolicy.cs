/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Platform.Sync.Contracts;

/// <summary>Política de sincronização de uma tabela, registada pelo módulo dono da tabela.</summary>
public sealed record SyncTablePolicy(
    string Table,
    string DeviceType,
    string Ops, // subconjunto de "IUD" permitido em push ("" = só pull)
    IReadOnlySet<string>? WritableColumns, // null = todas exceto auditoria
    string? VesselColumn, // coluna com a embarcação (âmbito)
    string? ParentFishingColumn, // coluna com a pesca-mãe (âmbito via fps.FISHING)
    bool ServerAuthoritative = false,
    string? DeviceColumn = null, // coluna com o dispositivo dono do registo (ex.: sessões de caixa do POS)
    bool Global = false, // dados comuns a todos os dispositivos do tipo (ex.: compradores, preços)
    ParentDeviceScope? ParentDevice = null
); // âmbito herdado do registo-pai dono do dispositivo (ex.: movimentos da sessão de caixa)
