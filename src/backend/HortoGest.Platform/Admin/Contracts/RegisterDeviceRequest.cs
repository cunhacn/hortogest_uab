/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Platform.Admin.Contracts;

public sealed record RegisterDeviceRequest(
    Guid DeviceId,
    string Name,
    string DeviceType,
    string? Model,
    string? SerialNo,
    string? PublicKeyPem,
    string? AppVersion
);
