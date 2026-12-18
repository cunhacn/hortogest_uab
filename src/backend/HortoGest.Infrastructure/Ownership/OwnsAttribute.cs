/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Ownership;

/// <summary>
/// Declara que o serviço é o único que cria, altera e elimina a entidade (regra #3 do método CRUD/AD, ADR-052). Com
/// <see cref="Subtypes"/>, o serviço só é dono das linhas desses subtipos (ex.: documentos de venda FR); os outros
/// subtipos têm donos próprios.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class OwnsAttribute(Type entity) : Attribute
{
    public Type Entity { get; } = entity;

    /// <summary>Subtipos (valores do discriminador registado em <see cref="OwnershipRegistry"/>), separados por vírgulas.</summary>
    public string? Subtypes { get; init; }
}
