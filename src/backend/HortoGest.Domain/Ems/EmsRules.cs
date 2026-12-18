/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;

namespace HortoGest.Domain.Ems;

/// <summary>Cálculos do EMS (despesas, remunerações e resultados). Valores monetários em cêntimos.</summary>
public static class EmsRules
{
    public const string Draft = "DRAFT",
        Submitted = "SUBMITTED",
        Approved = "APPROVED",
        Rejected = "REJECTED",
        Paid = "PAID",
        Cancelled = "CANCELLED";

    /// <summary>Cêntimos de um montante em kwanzas (meio para longe do zero).</summary>
    public static long Cents(decimal kz) =>
        (long)Math.Round(kz * 100m, MidpointRounding.AwayFromZero);

    private static long RoundAway(decimal x) => (long)Math.Round(x, MidpointRounding.AwayFromZero);

    // ------------------------------------------------------------------ despesas (EMSR-003, EMSR-005)

    /// <summary>
    /// EMSR-003: níveis de aprovação exigidos por uma despesa — as regras que abrangem o valor e a categoria, por nível; em
    /// cada nível a regra da categoria prevalece sobre a geral (um papel por nível).
    /// </summary>
    public static IReadOnlyList<ApprovalLevel> ApprovalLevels(
        long amount,
        int category,
        IEnumerable<ApprovalRuleSpec> rules
    ) =>
        rules
            .Where(r =>
                (r.Category is null || r.Category == category)
                && amount >= r.Min
                && (r.Max is null || amount <= r.Max)
            )
            .OrderBy(r => r.Level)
            .ThenBy(r => r.Category is null ? 1 : 0)
            .DistinctBy(r => r.Level)
            .Select(r => new ApprovalLevel(r.Level, r.Role))
            .ToList();

    /// <summary>EMSR-005: contravalor em kwanzas (cêntimos) ao câmbio indicado.</summary>
    public static long ToAoa(long cents, decimal rate) =>
        rate > 0
            ? RoundAway(cents * rate)
            : throw new DomainException([new("EMSR-005", "Taxa de câmbio inválida.")]);

    /// <summary>EMSR-005: contravalor em kwanzas de um total na moeda da despesa.</summary>
    public static decimal AmountAoa(decimal gross, decimal rate) =>
        ToAoa(Cents(gross), rate) / 100m;

    // ------------------------------------------------------------------ remunerações (EMS-RF-007, EMSR-007)

    /// <summary>Percentagem ao cêntimo, meio para cima.</summary>
    public static long PercentCents(long cents, decimal pct) =>
        FloorDiv(cents * RoundAway(pct * 100) + 5000, 10000);

    private static long FloorDiv(long a, long b) => (long)Math.Floor((decimal)a / b);

    /// <summary>
    /// IRT Grupo A (Lei n.º 14/25): parcela fixa + (matéria coletável − excesso) × taxa, pelo escalão da matéria coletável; o
    /// 1.º escalão inclui o zero e cada escalão inclui o limite superior.
    /// </summary>
    public static long Irt(long taxable, IReadOnlyList<IrtBracketSpec> table)
    {
        if (taxable <= 0 || table.Count == 0)
            return 0;
        var b = table
            .Where(x => taxable > x.Lower || x.Lower == 0)
            .OrderByDescending(x => x.Lower)
            .FirstOrDefault();
        if (b is null || (b.Upper is { } up && taxable > up))
            throw new DomainException([new("EMS-RF-007", "Tabela do IRT incompleta.")]);
        return b.Fixed + FloorDiv((taxable - b.Excess) * b.RateBp + 5000, 10000);
    }

    /// <summary>
    /// Recibo de vencimento: INSS do trabalhador e da entidade empregadora, IRT sobre o ilíquido menos o INSS do trabalhador
    /// e adiantamentos descontados até ao líquido disponível.
    /// </summary>
    public static Payslip PayslipOf(
        long gross,
        long? openAdvances,
        IReadOnlyList<IrtBracketSpec> table,
        decimal? inssEmployeePct = 3,
        decimal? inssEmployerPct = 8
    )
    {
        if (gross < 0)
            throw new DomainException([
                new("EMS-RF-007", "O vencimento ilíquido não pode ser negativo."),
            ]);
        var ie = PercentCents(gross, inssEmployeePct ?? 3);
        var er = PercentCents(gross, inssEmployerPct ?? 8);
        var taxable = gross - ie;
        var irt = Irt(taxable, table);
        var available = Math.Max(gross - ie - irt, 0);
        var adv = Math.Min(Math.Max(openAdvances ?? 0, 0), available);
        return new(gross, ie, er, taxable, irt, adv, gross - ie - irt - adv);
    }

    /// <summary>EMSR-007: montante do quinhão — (vendas líquidas − custos comuns) × percentagem da tripulação.</summary>
    public static long CrewSharePool(long netRevenue, long commonCosts, decimal crewPercent) =>
        netRevenue - commonCosts <= 0
            ? 0
            : FloorDiv((netRevenue - commonCosts) * RoundAway(crewPercent * 100), 10000);

    /// <summary>EMSR-007: quinhão de cada tripulante pelos pontos, pelo maior resto.</summary>
    public static long[] CrewShareSplit(long pool, IReadOnlyList<decimal> points) =>
        Apportion.ByWeights(pool, points.Select(p => RoundAway(p * 100)).ToList());

    // ------------------------------------------------------------------ resultados (EMSR-008)

    /// <summary>EMSR-008: distribuível = resultado − retenção (nunca negativo), ou o montante pedido se não o exceder.</summary>
    public static long ProfitDistributable(
        long revenue,
        long expenses,
        long retained,
        long? requested
    )
    {
        var max = Math.Max(revenue - expenses - retained, 0);
        if (requested is null)
            return max;
        return requested < 0 || requested > max
            ? throw new DomainException([
                new(
                    "EMSR-008",
                    "O montante a distribuir não pode exceder o resultado menos as retenções."
                ),
            ])
            : requested.Value;
    }

    /// <summary>EMSR-008: repartição pelas quotas em vigor (4 casas decimais) pelo maior resto — a soma é exatamente o montante.</summary>
    public static long[] ProfitSplit(long amount, IReadOnlyList<decimal> shares)
    {
        if (shares.Count == 0)
            throw new DomainException([
                new(
                    "EMSR-008",
                    "A embarcação não tem sócios com quota em vigor no fim do período."
                ),
            ]);
        var w = shares.Select(s => RoundAway(s * 10000)).ToList();
        if (w.Sum() != 1_000_000)
            throw new DomainException([
                new(
                    "FPL-009",
                    $"As quotas somam {(w.Sum() / 10000m).Normalize()}% (devem somar 100%)."
                ),
            ]);
        return amount == 0 ? new long[shares.Count] : Apportion.ByWeights(amount, w);
    }

    // ------------------------------------------------------------------ validações sem base de dados

    /// <summary>EMSR-003: regra de aprovação válida.</summary>
    public static IReadOnlyList<RuleViolation> ApprovalRuleViolations(
        int level,
        decimal min,
        decimal? max,
        string role,
        IReadOnlyCollection<string> roles
    )
    {
        var v = new List<RuleViolation>();
        if (level < 1)
            v.Add(new("EMSR-003", "O nível começa em 1."));
        if (max is not null && max < min)
            v.Add(new("EMSR-003", "O valor máximo é inferior ao mínimo."));
        if (!roles.Contains(role))
            v.Add(new("EMSR-003", "Papel inválido."));
        return v;
    }

    /// <summary>EMS-RF-006: despesa recorrente válida.</summary>
    public static IReadOnlyList<RuleViolation> RecurringViolations(
        string frequency,
        decimal amount,
        DateOnly nextDue,
        DateOnly? end
    )
    {
        var v = new List<RuleViolation>();
        if (frequency is not ("MONTHLY" or "QUARTERLY" or "YEARLY"))
            v.Add(new("EMS-RF-006", "Periodicidade inválida."));
        if (amount < 0)
            v.Add(new("EMS-RF-006", "O valor não pode ser negativo."));
        if (end is { } e && e < nextDue)
            v.Add(new("EMS-RF-006", "O fim do contrato é anterior à próxima ocorrência."));
        return v;
    }

    /// <summary>EMS-RF-007: tabela do IRT de uma data — começa em 0, escalões contínuos, último sem limite, taxas entre 0 e 100 %.</summary>
    public static IReadOnlyList<RuleViolation> IrtTableViolations(
        IReadOnlyList<(decimal Lower, decimal? Upper, decimal RatePct)> brackets
    )
    {
        var all = brackets.OrderBy(b => b.Lower).ToList();
        var v = new List<RuleViolation>();
        if (!all.Any(b => b.Lower == 0))
            v.Add(new("EMS-RF-007", "A tabela começa em 0 Kz."));
        foreach (var b in all.Where(b => b.Lower != 0 && !all.Any(x => x.Upper == b.Lower)))
            v.Add(
                new(
                    "EMS-RF-007",
                    $"O escalão que começa em {b.Lower.Normalize()} Kz não continua o anterior."
                )
            );
        if (all.Count > 0 && all[^1].Upper is not null)
            v.Add(new("EMS-RF-007", "O último escalão não tem limite superior."));
        if (all.Any(b => b.RatePct is < 0 or > 100))
            v.Add(new("EMS-RF-007", "Taxas entre 0 e 100 %."));
        return v;
    }
}
