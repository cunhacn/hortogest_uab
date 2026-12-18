/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure;
using Microsoft.AspNetCore.Http;

namespace HortoGest.Platform.Security;

/// <summary>Contexto do pedido HTTP para a auditoria (utilizador, dispositivo X-Device-Id, IP, correlação W3C).</summary>
public sealed class HttpRequestContext(IHttpContextAccessor accessor) : IRequestContext
{
    private HttpContext? Http => accessor.HttpContext;
    public Guid? UserId => Http?.User.UserId();
    public Guid? DeviceId =>
        Guid.TryParse(Http?.Request.Headers["X-Device-Id"].ToString(), out var g) ? g : null;
    public string? IpAddress => Http?.Connection.RemoteIpAddress?.ToString();
    public string? CorrelationId =>
        System.Diagnostics.Activity.Current?.TraceId.ToString() ?? Http?.TraceIdentifier;
}
