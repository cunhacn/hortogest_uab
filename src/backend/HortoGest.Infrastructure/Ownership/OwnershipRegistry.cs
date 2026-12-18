/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Reflection;

namespace HortoGest.Infrastructure.Ownership;

/// <summary>
/// Mapa classe → serviço dono (matriz CRUD/AD), construído a partir dos atributos <see cref="OwnsAttribute"/> e
/// <see cref="OwnsPartAttribute"/> dos serviços dos módulos. Rejeita dois donos para a mesma classe (ou subtipo).
/// </summary>
public sealed class OwnershipRegistry
{
    private readonly Dictionary<Type, Dictionary<string, Type>> _owners = [];
    private readonly Dictionary<Type, Type> _parts = [];
    private readonly Dictionary<Type, Func<object, string?>> _discriminators = [];

    /// <summary>Discriminadores das tabelas com subtipos (uma tabela, vários donos).</summary>
    public OwnershipRegistry Discriminate<T>(Func<T, string?> subtype)
        where T : class
    {
        _discriminators[typeof(T)] = o => subtype((T)o);
        return this;
    }

    public OwnershipRegistry Scan(params Assembly[] assemblies)
    {
        foreach (
            var t in assemblies.SelectMany(a => a.GetTypes()).Where(t => t.IsClass && !t.IsAbstract)
        )
        {
            foreach (var o in t.GetCustomAttributes<OwnsAttribute>())
                Add(o.Entity, t, o.Subtypes);
            foreach (var p in t.GetCustomAttributes<OwnsPartAttribute>())
            {
                if (_parts.TryGetValue(p.Part, out var w) && w != p.Whole)
                    throw new InvalidOperationException(
                        $"{p.Part.Name} é parte de {w.Name} e de {p.Whole.Name}."
                    );
                _parts[p.Part] = p.Whole;
            }
        }
        return this;
    }

    private void Add(Type entity, Type service, string? subtypes)
    {
        var byType = _owners.TryGetValue(entity, out var d) ? d : _owners[entity] = [];
        foreach (
            var s in (subtypes ?? "*").Split(
                ',',
                StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries
            )
        )
        {
            if (byType.TryGetValue(s, out var other) && other != service)
                throw new InvalidOperationException(
                    $"Dois donos para {entity.Name}{(s == "*" ? "" : " (" + s + ")")}: {other.Name} e {service.Name} (ADR-052)."
                );
            byType[s] = service;
        }
    }

    /// <summary>Entidades com dono (as restantes são técnicas: auditoria, registo de alterações, outbox…).</summary>
    public IEnumerable<Type> OwnedEntities => _owners.Keys.Concat(_parts.Keys);

    public IReadOnlyDictionary<Type, Type> Parts => _parts;

    /// <summary>Donos da entidade (por subtipo; "*" quando não tem subtipos).</summary>
    public IReadOnlyDictionary<string, Type> OwnersOf(Type entity) =>
        _owners.TryGetValue(entity, out var d) ? d : new Dictionary<string, Type>();

    public bool IsRestricted(Type entity) =>
        _owners.ContainsKey(entity) || _parts.ContainsKey(entity);

    /// <summary>O serviço pode gravar esta instância?</summary>
    public bool MayWrite(Type service, object entity)
    {
        var t = entity.GetType();
        if (_parts.TryGetValue(t, out var whole))
            return _owners.TryGetValue(whole, out var w) && w.ContainsValue(service);
        if (!_owners.TryGetValue(t, out var owners))
            return true;
        if (owners.TryGetValue("*", out var only))
            return only == service;
        var sub = _discriminators.TryGetValue(t, out var f) ? f(entity) : null;
        return sub is not null && owners.TryGetValue(sub, out var o) && o == service;
    }
}
