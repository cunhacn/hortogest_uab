/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Ems.Contracts;

public sealed record CostLine(
    DateOnly Date,
    decimal CostAoa,
    decimal AmountAoa,
    string CostClass,
    string Category,
    string CostCenter,
    string Vessel,
    string Fishing,
    string Supplier
);
