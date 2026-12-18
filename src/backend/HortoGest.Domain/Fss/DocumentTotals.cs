/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Fss;

/// <summary>Totais do documento em cêntimos (assinatura AGT e SAF-T).</summary>
public sealed record DocumentTotals(long NetTotal, long TaxPayable, long GrossTotal);
