/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Platform.Admin.Contracts;

public sealed record UpdateDeviceRequest(string Name, int? AssignedVesselId);
