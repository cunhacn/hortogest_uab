/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HortoGest.Infrastructure.Rules;

/// <summary>Contexto de uma execução das regras (uma gravação).</summary>
public sealed class RuleContext(HortoGestDbContext db, DateTime now)
{
    public HortoGestDbContext Db { get; } = db;
    public DateTime Now { get; } = now;
    public ChangeContext Changes => Db.Changes;
    public List<RuleViolation> Violations { get; } = [];

    private IRequestContext? _request;
    private bool _requestResolved;

    /// <summary>Pedido em curso (utilizador e dispositivo); nulo nas tarefas do sistema.</summary>
    public IRequestContext? Request
    {
        get
        {
            if (_requestResolved)
                return _request;
            _requestResolved = true;
            try
            {
                _request =
                    Microsoft.EntityFrameworkCore.Infrastructure.AccessorExtensions.GetService<IRequestContext>(
                        Db
                    );
            }
            catch (InvalidOperationException) { }
            return _request;
        }
    }

    public Guid? UserId => Request?.UserId;
    public Guid? DeviceId => Request?.DeviceId;

    /// <summary>Tipo do dispositivo do pedido (POS, TABLET, …), ou nulo.</summary>
    public async Task<string?> DeviceTypeAsync(CancellationToken ct) =>
        DeviceId is { } d ? (await Db.Device.FindAsync([d], ct))?.DevDeviceType : null;

    private readonly Dictionary<string, string?> _params = [];

    /// <summary>Valor de um parâmetro do sistema (plt.SYSTEM_PARAMETER), em cache durante a gravação.</summary>
    public async Task<string?> ParamAsync(string code, CancellationToken ct)
    {
        if (_params.TryGetValue(code, out var v))
            return v;
        v = (
            await Db.SystemParameter.AsNoTracking().FirstOrDefaultAsync(p => p.ParCode == code, ct)
        )?.ParValue;
        return _params[code] = v;
    }

    public async Task<decimal> ParamAsync(string code, decimal fallback, CancellationToken ct) =>
        decimal.TryParse(
            await ParamAsync(code, ct),
            System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture,
            out var d
        )
            ? d
            : fallback;

    public void Fail(string ruleId, string message) =>
        Violations.Add(new RuleViolation(ruleId, message));

    public void Warn(string ruleId, string message) =>
        Changes.Warnings.Add(new RuleViolation(ruleId, message));

    private readonly Dictionary<object, (string Source, string? RuleId)> _sources = new(
        ReferenceEqualityComparer.Instance
    );

    /// <summary>Regista que a alteração desta entidade foi feita por uma regra (lido pelos históricos de estado).</summary>
    public void MarkByRule(object entity, string ruleId) => _sources[entity] = ("RULE", ruleId);

    /// <summary>Origem da alteração de uma entidade: a regra que a alterou ou a origem corrente (USER, SYNC).</summary>
    public (string Source, string? RuleId) SourceOf(object entity) =>
        _sources.TryGetValue(entity, out var s) ? s : (Changes.Source, Changes.RuleId);

    /// <summary>Acumuladores partilhados entre linhas da mesma gravação (ex.: imputações já validadas de um pagamento).</summary>
    public Dictionary<string, decimal> Totals { get; } = [];

    public decimal AddTotal(string key, decimal value) =>
        Totals[key] = Totals.GetValueOrDefault(key) + value;

    /// <summary>Estado partilhado pelas regras durante uma gravação (ex.: o avaliador das regras dinâmicas).</summary>
    public Dictionary<object, object> Items { get; } = [];

    /// <summary>Data corrente (UTC).</summary>
    public DateOnly Today => DateOnly.FromDateTime(Now);

    /// <summary>Verdadeiro se a propriedade mudou nesta gravação (sempre verdadeiro numa inserção).</summary>
    public static bool Changed<T, TP>(
        EntityEntry<T> e,
        System.Linq.Expressions.Expression<Func<T, TP>> prop
    )
        where T : class =>
        e.State == EntityState.Added
        || (
            e.State == EntityState.Modified
            && !Equals(e.Property(prop).OriginalValue, e.Property(prop).CurrentValue)
        );

    public static TP Original<T, TP>(
        EntityEntry<T> e,
        System.Linq.Expressions.Expression<Func<T, TP>> prop
    )
        where T : class => e.Property(prop).OriginalValue;

    /// <summary>Entidades do tipo pedido no estado final da gravação: as da base mais as alterações pendentes.</summary>
    public Task<List<T>> ProjectedAsync<T>(
        IQueryable<T> fromDb,
        Func<T, bool> belongs,
        CancellationToken ct
    )
        where T : class => Db.ProjectedAsync(fromDb, belongs, ct);
}
