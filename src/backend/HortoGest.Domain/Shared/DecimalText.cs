/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Shared;

/// <summary>Formatação de decimais nas mensagens.</summary>
public static class DecimalText
{
    /// <summary>Decimal sem zeros à direita (100.0000 → 100).</summary>
    public static decimal Normalize(this decimal d) => d / 1.000000000000000000000000000000000m;
}
