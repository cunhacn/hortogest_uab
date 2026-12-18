/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Fps;

/// <summary>Quota de um sócio numa embarcação.</summary>
public sealed record Shareholding(int Partner, decimal Percent, bool Active);
