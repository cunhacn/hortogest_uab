/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Ems.Contracts;

public sealed record IrtBracketInput(
    decimal LowerAoa,
    decimal? UpperAoa,
    decimal FixedAoa,
    decimal RatePct,
    decimal ExcessOverAoa
);
