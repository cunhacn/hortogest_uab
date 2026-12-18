/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Platform.Admin.Contracts;

public sealed record RoleAssignment(string Role, int? VesselId, DateOnly? ValidTo);
