/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Ownership;

/// <summary>
/// Declara uma entidade que é parte (composição) de outra: pode ser escrita por qualquer dono da entidade
/// <see cref="Whole"/> (ex.: as linhas e os pagamentos de um documento de venda são escritos pelo serviço do subtipo).
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class OwnsPartAttribute(Type part, Type whole) : Attribute
{
    public Type Part { get; } = part;
    public Type Whole { get; } = whole;
}
