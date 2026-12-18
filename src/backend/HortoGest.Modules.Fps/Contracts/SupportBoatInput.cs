/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fps.Contracts;

public sealed record SupportBoatInput(
    int BoatId,
    string? SkipperName,
    short? CrewCount,
    string PaymentType,
    decimal AgreedAmount,
    decimal AgreedBoxes
);
