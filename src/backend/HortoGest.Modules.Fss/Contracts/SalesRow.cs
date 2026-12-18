/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fss.Contracts;

public sealed record SalesRow(
    int Sign,
    DateOnly Day,
    string Buyer,
    string Product,
    string Fishing,
    string Terms,
    decimal Qty,
    decimal Net,
    decimal Tax
);
