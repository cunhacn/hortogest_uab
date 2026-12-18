/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Ems;

/// <summary>Recibo de vencimento em cêntimos.</summary>
public sealed record Payslip(long Gross, long InssEmployee, long InssEmployer, long Taxable, long Irt, long Advances, long Net);
