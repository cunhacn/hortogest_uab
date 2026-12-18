/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Tenancy.Catalog;

public sealed class TenantMigration
{
    public int TmgId { get; set; }
    public int TmgTntId { get; set; }
    public string TmgName { get; set; } = "";
    public DateTime TmgAppliedAt { get; set; }
}
