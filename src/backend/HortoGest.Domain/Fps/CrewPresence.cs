/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Fps;

/// <summary>Tripulante para as condições de início: presença (null = por confirmar) e se pode ser mestre.</summary>
public sealed record CrewPresence(int EmployeeId, bool CanBeMaster, bool? Present);
