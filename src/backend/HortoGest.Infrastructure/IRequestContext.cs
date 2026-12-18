/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure;

/// <summary>Contexto do pedido atual (utilizador, dispositivo, IP, correlação) usado na auditoria.</summary>
public interface IRequestContext
{
    Guid? UserId { get; }
    Guid? DeviceId { get; }
    string? IpAddress { get; }
    string? CorrelationId { get; }
}
