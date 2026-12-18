/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Ems;

/// <summary>Escalão do IRT em cêntimos; taxa em pontos base (24,5 % = 2450).</summary>
public sealed record IrtBracketSpec(long Lower, long? Upper, long Fixed, int RateBp, long Excess);
