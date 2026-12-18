/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Tenancy.Catalog;

public sealed class TenantEvent
{
    public long TneId { get; set; }
    public int? TneTntId { get; set; }
    public DateTime TneOccurredAt { get; set; }
    public Guid? TneUsrId { get; set; }
    public string TneAction { get; set; } = "";
    public string? TneDetails { get; set; }
}
