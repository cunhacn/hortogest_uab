/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure;

public sealed class SystemRequestContext : IRequestContext
{
    public Guid? UserId => null;
    public Guid? DeviceId => null;
    public string? IpAddress => null;
    public string? CorrelationId => null;
}
