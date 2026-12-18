/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fps.Contracts;

public sealed record TankInput(
    string Name,
    string TankType,
    string Preservation,
    decimal? LengthM,
    decimal? WidthM,
    decimal? HeightM,
    decimal VolumeM3,
    decimal? KgPerM3,
    bool IsActive = true
);
