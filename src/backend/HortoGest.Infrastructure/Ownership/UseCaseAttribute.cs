/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Ownership;

/// <summary>Caso de uso que o serviço implementa (ex.: UC-FPS-09) — a linha da matriz CRUD/AD.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class UseCaseAttribute(string id) : Attribute
{
    public string Id { get; } = id;
}
