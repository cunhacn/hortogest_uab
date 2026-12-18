/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Tenancy.Catalog;

/// <summary>Operador da aplicação de Gestão de Empresas (cat.PLATFORM_OPERATOR).</summary>
public sealed class PlatformOperator
{
    public Guid PloUsrId { get; set; }
    public string PloRole { get; set; } = "OPERATOR";
    public bool PloIsActive { get; set; } = true;
    public DateTime PloCreatedAt { get; set; }
    public Guid? PloCreatedBy { get; set; }
    public DateTime? PloUpdatedAt { get; set; }
    public Guid? PloUpdatedBy { get; set; }
    public int PloRowVersion { get; set; }
}
