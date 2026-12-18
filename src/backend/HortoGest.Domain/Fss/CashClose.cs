/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Fss;

/// <summary>Fecho de caixa (cêntimos).</summary>
public sealed record CashClose(long Expected, long Difference, bool RequiresJustification);
