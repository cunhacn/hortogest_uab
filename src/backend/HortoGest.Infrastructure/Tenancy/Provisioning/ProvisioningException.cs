/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Tenancy.Provisioning;

public sealed class ProvisioningException(string rule, string message)
    : Exception($"{rule}: {message}")
{
    public string Rule { get; } = rule;
}
