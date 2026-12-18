/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Platform.Sync.Contracts;

namespace HortoGest.Platform.Sync;

public sealed class SyncRegistry
{
    private readonly List<SyncTablePolicy> _policies = [];

    public void Add(SyncTablePolicy p) => _policies.Add(p);

    public SyncTablePolicy? Find(string deviceType, string table) =>
        _policies.FirstOrDefault(p =>
            p.DeviceType == deviceType && p.Table.Equals(table, StringComparison.OrdinalIgnoreCase)
        );

    public IEnumerable<SyncTablePolicy> For(string deviceType) =>
        _policies.Where(p => p.DeviceType == deviceType);
}
