/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Fss;

/// <summary>Fatura em aberto de um comprador: vencimento, data do documento e valor em dívida (cêntimos).</summary>
public sealed record OpenItem(Guid Uid, DateOnly Due, DateOnly DocumentDate, long Open);
