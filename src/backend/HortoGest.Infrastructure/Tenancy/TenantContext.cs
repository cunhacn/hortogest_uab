/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Persistence;
using HortoGest.Infrastructure.Tenancy.Catalog;

namespace HortoGest.Infrastructure.Tenancy;

public sealed class TenantContext(TenantStore store, TenantConnections connections) : ITenantContext
{
    private TenantInfo? _tenant;
    private bool _defaultTried;
    public string? Source { get; private set; }

    public TenantInfo? Tenant
    {
        get
        {
            // Fallback de desenvolvimento/instalação de empresa única (HortoGest:Tenancy:DefaultTenant)
            if (_tenant is null && !_defaultTried)
            {
                _defaultTried = true;
                if (store.DefaultTenantCode is { Length: > 0 } code && store.Find(code) is { } t)
                {
                    _tenant = t;
                    Source = "DEFAULT";
                }
            }
            return _tenant;
        }
    }

    public bool HasTenant => Tenant is not null;

    public void Set(TenantInfo tenant, string source)
    {
        if (_tenant is not null && _tenant.Id != tenant.Id && Source is not ("DEFAULT" or null))
            throw new InvalidOperationException("A empresa do pedido já foi definida.");
        _tenant = tenant;
        Source = source;
    }

    public void Switch(TenantInfo tenant)
    {
        _tenant = tenant;
        Source = "SWITCH";
    }

    public DatabaseTarget Database =>
        Tenant is { } t ? connections.For(t) : throw new TenantRequiredException();
}
