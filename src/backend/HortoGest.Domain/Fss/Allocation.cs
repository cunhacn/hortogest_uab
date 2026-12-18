/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Fss;

/// <summary>Imputação de um recebimento a uma fatura (cêntimos).</summary>
public sealed record Allocation(Guid Uid, long Amount);
