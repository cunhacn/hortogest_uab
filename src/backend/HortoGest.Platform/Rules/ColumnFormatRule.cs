/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Reflection;
using System.Text.RegularExpressions;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Rules;
using HortoGest.Platform.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Platform.Rules;

/// <summary>
/// Validações declarativas das colunas antes da gravação (ADR-041): identificadores por algoritmo (IMO, IBAN — antes as
/// funções core.fn_is_valid_*) e as expressões regulares das restrições CHECK, com mensagem legível (a base também as
/// garante, mas o erro do MySQL não indica a regra).
/// </summary>
public sealed class ColumnFormatRule : IEntityRule
{
    private sealed record Check(
        PropertyInfo Prop,
        string Column,
        string Label,
        Func<string, bool> Valid,
        string Message
    );

    private readonly Dictionary<Type, List<Check>> _checks = [];
    private static readonly Regex RegexCheck = new(
        @"\{\{regex\((\w+), '(.*)'\)\}\}",
        RegexOptions.Compiled
    );

    public ColumnFormatRule(TableCatalog catalog)
    {
        foreach (var t in catalog.All)
        {
            var type = EntityTypes.Of(t.Name);
            if (type is null)
                continue;
            foreach (var c in t.Columns)
            {
                var prop = type.GetProperty(EntityTypes.Pascal(c.Name));
                if (prop is null || prop.PropertyType != typeof(string))
                    continue;
                var label = c.Label ?? c.Name;
                if (c.Validator == "imo")
                    Add(
                        type,
                        new(
                            prop,
                            c.Name,
                            label,
                            Identifiers.IsValidImo,
                            $"{label}: número IMO inválido (dígito de controlo)."
                        )
                    );
                else if (c.Validator == "iban")
                    Add(
                        type,
                        new(
                            prop,
                            c.Name,
                            label,
                            Identifiers.IsValidIban,
                            $"{label}: IBAN inválido (ISO 13616, mod 97)."
                        )
                    );
                if (c.Check is { } ck && RegexCheck.Match(ck) is { Success: true } m)
                {
                    var rx = new Regex(
                        m.Groups[2].Value.Replace("''", "'"),
                        RegexOptions.CultureInvariant,
                        TimeSpan.FromMilliseconds(200)
                    );
                    Add(
                        type,
                        new(
                            prop,
                            c.Name,
                            label,
                            rx.IsMatch,
                            $"{label}: formato inválido (ck_{c.Name.ToLowerInvariant()})."
                        )
                    );
                }
            }
        }
        Types = _checks.Keys.ToList();
    }

    private void Add(Type t, Check c) =>
        (_checks.TryGetValue(t, out var l) ? l : _checks[t] = []).Add(c);

    public IReadOnlyCollection<Type> Types { get; }

    public ValueTask ValidateAsync(RuleContext ctx, EntityEntry e, CancellationToken ct)
    {
        if (e.State is not (EntityState.Added or EntityState.Modified))
            return ValueTask.CompletedTask;
        foreach (var c in _checks[e.Entity.GetType()])
        {
            var p = e.Property(c.Prop.Name);
            if (e.State == EntityState.Modified && !p.IsModified)
                continue;
            if (p.CurrentValue is string s && !c.Valid(s))
                ctx.Fail("CHECK", c.Message);
        }
        return ValueTask.CompletedTask;
    }
}
