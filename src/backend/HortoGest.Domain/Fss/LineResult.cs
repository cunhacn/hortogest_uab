/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Fss;

/// <summary>Linha de documento calculada (cêntimos).</summary>
public sealed record LineResult(long UnitPriceCents, long NetCents, long TaxCents);
