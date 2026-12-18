/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Tenancy;

/// <summary>Erro quando um pedido precisa de uma empresa e nenhuma foi indicada (subdomínio, X-Tenant, sessão).</summary>
public sealed class TenantRequiredException()
    : InvalidOperationException(
        "TENANT-REQUIRED: indique a empresa (subdomínio, cabeçalho X-Tenant ou código da empresa)."
    );
