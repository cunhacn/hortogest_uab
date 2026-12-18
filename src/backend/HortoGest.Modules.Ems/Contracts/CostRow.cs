/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Ems.Contracts;

public sealed record CostRow(
    string Key,
    int Count,
    decimal AmountAoa,
    decimal CostAoa,
    decimal Capex,
    decimal Opex
);
