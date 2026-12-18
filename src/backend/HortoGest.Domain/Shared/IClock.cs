/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Shared;

/// <summary>Relógio injetável — permite testar regras dependentes da data.</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
