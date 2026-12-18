/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Tenancy.Catalog;

public static class TenantStatus
{
    public const string Provisioning = "PROVISIONING",
        Active = "ACTIVE",
        Suspended = "SUSPENDED",
        Archived = "ARCHIVED",
        Failed = "FAILED";
}
