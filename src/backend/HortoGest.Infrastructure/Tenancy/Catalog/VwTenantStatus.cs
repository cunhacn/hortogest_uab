/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Tenancy.Catalog;

/// <summary>Vista cat.vw_tenant_status — estado derivado da empresa (ADR-053). Só de leitura.</summary>
public sealed class VwTenantStatus
{
    public int TntId { get; set; }

    /// <summary>PROVISIONING, ACTIVE, SUSPENDED, ARCHIVED ou FAILED.</summary>
    public string Status { get; set; } = "";

    /// <summary>Motivo da suspensão em curso.</summary>
    public string? StatusReason { get; set; }

    /// <summary>Última migração aplicada.</summary>
    public string? LastMigration { get; set; }
}
