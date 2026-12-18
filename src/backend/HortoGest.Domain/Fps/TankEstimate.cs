/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Fps;

/// <summary>Estimativa da produção de um porão.</summary>
public sealed record TankEstimate(decimal VolumeM3, decimal WeightKg, decimal Boxes);
