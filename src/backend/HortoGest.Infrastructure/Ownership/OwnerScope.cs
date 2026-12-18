/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Ownership;

/// <summary>
/// Serviço dono em execução no fluxo assíncrono corrente. As gravações feitas dentro do âmbito só podem tocar nas
/// entidades desse serviço (verificado pelo <see cref="OwnershipInterceptor"/>).
/// </summary>
public static class OwnerScope
{
    private static readonly AsyncLocal<Type?> CurrentOwner = new();

    public static Type? Current => CurrentOwner.Value;

    public static IDisposable Enter(Type service)
    {
        var previous = CurrentOwner.Value;
        CurrentOwner.Value = service;
        return new Exit(previous);
    }

    private sealed class Exit(Type? previous) : IDisposable
    {
        public void Dispose() => CurrentOwner.Value = previous;
    }
}
