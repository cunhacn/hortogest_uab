/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Ems;
using HortoGest.Domain.Fps;
using HortoGest.Domain.Fss;
using HortoGest.Domain.Shared;
using Xunit;

namespace HortoGest.Domain.Tests;

/// <summary>Cenários das regras de negócio do domínio (sem base de dados).</summary>
public class DomainScenarioTests
{
    private static readonly DateTime Now = new(2026, 10, 19, 6, 0, 0, DateTimeKind.Utc);

    private static DateOnly Day(int offset) => DateOnly.FromDateTime(Now).AddDays(offset);

    private static List<string> Ids(IEnumerable<RuleViolation> v) =>
        v.Select(x => x.RuleId).ToList();

    [Theory]
    [InlineData(60, 40, true)]
    [InlineData(60, 30, false)]
    [InlineData(100, 0.0001, false)]
    public void Shares_must_sum_100(double a, double b, bool ok) =>
        Assert.Equal(
            ok,
            FishingRules
                .ShareholdingViolations([new(1, (decimal)a, true), new(2, (decimal)b, true)])
                .Count == 0
        );

    [Fact]
    public void Duplicate_partner_violates_FPL008() =>
        Assert.Contains(
            "FPL-008",
            Ids(FishingRules.ShareholdingViolations([new(1, 50, true), new(1, 50, true)]))
        );

    [Fact]
    public void Profit_distribution_loses_no_cents() =>
        Assert.Equal(
            10_000_001,
            EmsRules.ProfitSplit(10_000_001, [33.3333m, 33.3333m, 33.3334m]).Sum()
        );

    [Theory]
    [InlineData("PLANNED", "IN_PROGRESS", true)]
    [InlineData("PENDING", "PLANNED", true)]
    [InlineData("PLANNED", "COMPLETED", false)]
    [InlineData("IN_PROGRESS", "CANCELLED", false)]
    [InlineData("COMPLETED", "CANCELLED", false)]
    public void Fishing_state_machine(string from, string to, bool allowed) =>
        Assert.Equal(allowed, FishingRules.TransitionAllowed(from, to));

    [Fact]
    public void Weather_risk_FPL015()
    {
        var from = Now.AddDays(1);
        var to = from.AddHours(12);
        string Risk(double h, decimal wind, decimal wave, decimal? gust = null) =>
            FishingRules.WeatherRisk([new(from.AddHours(h), wind, wave, gust)], from, to, new());
        Assert.Equal("GREEN", Risk(1, 8, 0.8m));
        Assert.Equal("AMBER", Risk(1, 18, 1.0m));
        Assert.Equal("RED", Risk(1, 10, 1.0m, 25));
        Assert.Equal("GREEN", Risk(20, 40, 4));
        Assert.True(
            FishingRules.WeatherAlert(
                "GREEN",
                "RED",
                FishingRules.Planned,
                Now.AddHours(10),
                24,
                Now
            )
        );
        Assert.False(
            FishingRules.WeatherAlert(
                "GREEN",
                "RED",
                FishingRules.Planned,
                Now.AddHours(30),
                24,
                Now
            )
        );
        Assert.False(
            FishingRules.WeatherAlert("AMBER", "GREEN", FishingRules.InProgress, Now, 24, Now)
        );
    }

    [Fact]
    public void Line_and_totals()
    {
        var l = Invoicing.Line(4, 2_500_000, 0, 14, "NOR");
        Assert.Equal(new LineResult(2_500_000, 10_000_000, 1_400_000), l);
        var t = Invoicing.Totals([l, Invoicing.Line(1, 12_345, 0, 14, "NOR")]);
        Assert.Equal(t.NetTotal + t.TaxPayable, t.GrossTotal);
        Assert.Equal(1_401_729, t.TaxPayable);
        Assert.Equal(
            "FSSR-010",
            Assert
                .Throws<DomainException>(() => Invoicing.Line(0, 100, 0, 14, "NOR"))
                .Violations[0]
                .RuleId
        );
        Assert.Equal(
            "FSSR-010",
            Assert
                .Throws<DomainException>(() => Invoicing.Line(1, 100, 101, 14, "NOR"))
                .Violations[0]
                .RuleId
        );
    }

    [Fact]
    public void Exempt_line_requires_reason_FSSR013()
    {
        Assert.Single(Invoicing.LineViolations("ISE", 0, null));
        Assert.Empty(Invoicing.LineViolations("ISE", 0, "M00"));
        Assert.Single(Invoicing.LineViolations("NOR", 0, null));
        Assert.Equal(0, Invoicing.Line(1, 100, 0, 0, "ISE").TaxCents);
    }

    [Fact]
    public void Credit_policy_FSSR001_002_003_012()
    {
        OpenItem Item(long open, int due) => new(Guid.NewGuid(), Day(due), Day(due - 7), open);
        List<string> Check(
            IReadOnlyList<OpenItem> items,
            long amount,
            bool authorized = true,
            bool identified = true
        ) =>
            Ids(
                Invoicing.CreditSaleViolations(
                    authorized,
                    10_000_000,
                    true,
                    identified,
                    items,
                    amount,
                    Day(0),
                    15
                )
            );
        Assert.Empty(Check([Item(7_980_000, 3)], 1_000_000));
        Assert.Equal(["FSSR-002"], Check([Item(7_980_000, 3)], 2_280_000));
        Assert.Equal(["FSSR-003"], Check([Item(1000, -16)], 100));
        Assert.Empty(Check([Item(1000, -15)], 100));
        Assert.Contains("FSSR-001", Check([], 100, authorized: false));
        Assert.Equal(["FSSR-012"], Check([], 100, identified: false));
    }

    [Fact]
    public void Fifo_allocation_FSSR009()
    {
        var (o, n) = (Guid.NewGuid(), Guid.NewGuid());
        var oldDoc = new OpenItem(o, Day(-2), Day(-9), 6000);
        var newDoc = new OpenItem(n, Day(5), Day(-2), 5000);
        var (allocs, left) = Invoicing.AllocateFifo(9000, [newDoc, oldDoc]);
        Assert.Equal([new Allocation(o, 6000), new Allocation(n, 3000)], allocs);
        Assert.Equal(0, left);
        Assert.Equal(7000, Invoicing.AllocateFifo(12_000, [newDoc]).Unallocated);
        Assert.Equal(
            "FSSR-009",
            Assert
                .Throws<DomainException>(() => Invoicing.AllocateFifo(0, [newDoc]))
                .Violations[0]
                .RuleId
        );
    }

    [Fact]
    public void Crew_share_split_EMSR007()
    {
        var parts = EmsRules.CrewShareSplit(9_200_000, [3m, 2m, 1m, 1m]);
        Assert.Equal(9_200_000, parts.Sum());
        Assert.True(parts[0] > parts[1] && parts[1] > parts[2]);
    }

    private static List<CrewPresence> Crew(
        int sailors,
        bool masterPresent = true,
        bool? extra = true
    ) =>
        [
            new(1, true, masterPresent),
            .. Enumerable.Range(2, sailors).Select(i => new CrewPresence(i, false, extra)),
        ];

    [Fact]
    public void Start_requires_master_minimum_and_confirmed_presences_FPL013()
    {
        Assert.Empty(FishingRules.StartViolations(Crew(8), 1, 20, 8));
        Assert.Contains(FishingRules.StartViolations(Crew(8, masterPresent: false), 0, 20, 8), v =>
            v.Message.Contains("mestre")
        );
        Assert.Contains(FishingRules.StartViolations(Crew(3), 0, 20, 8), v =>
            v.Message.Contains("mínimo")
        );
        Assert.Contains(FishingRules.StartViolations(Crew(8, extra: null), 0, 20, 1), v =>
            v.Message.Contains("confirmar")
        );
        Assert.Equal(["FPL-011"], Ids(FishingRules.StartViolations(Crew(8), 12, 20, 8)));
    }

    [Fact]
    public void Completion_FPL014_and_red_risk_FPL015()
    {
        var dep = new DateTime(2026, 10, 16, 4, 40, 0, DateTimeKind.Utc);
        Assert.Empty(FishingRules.FinishViolations(3150, true, dep, dep.AddHours(14)));
        Assert.Equal(3, FishingRules.FinishViolations(null, false, dep, dep).Count);
        Assert.Equal(["FPL-015"], Ids(FishingRules.RiskViolations("RED", null)));
        Assert.Empty(FishingRules.RiskViolations("RED", "Autorizado pelo gestor"));
    }

    [Fact]
    public void Tank_estimate_FPL020()
    {
        Assert.Equal(new TankEstimate(30, 24000, 960), FishingRules.Tank(40, 75, 800, 25));
        Assert.Equal(
            "FPL-020",
            Assert
                .Throws<DomainException>(() => FishingRules.Tank(40, 101, 800, 25))
                .Violations[0]
                .RuleId
        );
    }

    [Fact]
    public void Cash_close_and_minimum_price_FSSR011_006()
    {
        Assert.Equal(
            new CashClose(150_000, -600, true),
            Invoicing.CloseCash(50_000, [120_000], [20_000], 149_400, 500)
        );
        Assert.Single(Invoicing.PriceViolations(9_000, 10_000, false));
        Assert.Empty(Invoicing.PriceViolations(9_000, 10_000, true));
        Assert.Equal(["FSSR-007"], Ids(Invoicing.MovementViolations(10, 8, 3)));
        Assert.Single(Invoicing.ChainViolations("abc", "abd", "FR X/1"));
        Assert.Empty(Invoicing.ChainViolations(null, "abd", "FR X/1"));
    }

    private static readonly ApprovalRuleSpec[] Rules =
    [
        new(null, 0, null, "FINANCE", 1),
        new(null, 50_000_001, null, "MANAGEMENT", 2),
        new(7, 0, null, "MANAGEMENT", 1),
    ];

    [Fact]
    public void Approval_levels_by_amount_and_category_EMSR_003()
    {
        Assert.Equal(
            [new ApprovalLevel(1, "FINANCE")],
            EmsRules.ApprovalLevels(50_000_000, 1, Rules)
        );
        Assert.Equal(
            [new ApprovalLevel(1, "FINANCE"), new ApprovalLevel(2, "MANAGEMENT")],
            EmsRules.ApprovalLevels(50_000_001, 1, Rules)
        );
        Assert.Equal(
            [new ApprovalLevel(1, "MANAGEMENT")],
            EmsRules.ApprovalLevels(1_000, 7, Rules)
        ); // a regra da categoria prevalece no nível
    }

    [Fact]
    public void Distributable_never_exceeds_result_minus_retained_EMSR_008()
    {
        Assert.Equal(700, EmsRules.ProfitDistributable(2_000, 1_000, 300, null));
        Assert.Equal(0, EmsRules.ProfitDistributable(1_000, 2_000, 0, null));
        Assert.Throws<DomainException>(() => EmsRules.ProfitDistributable(2_000, 1_000, 300, 701));
    }

    [Fact]
    public void Foreign_currency_converted_to_aoa_EMSR_005()
    {
        Assert.Equal(102_050, EmsRules.ToAoa(100, 1020.5m));
        Assert.Equal(1020.50m, EmsRules.AmountAoa(1m, 1020.5m));
        Assert.Equal(
            "EMSR-005",
            Assert.Throws<DomainException>(() => EmsRules.ToAoa(100, 0)).Violations[0].RuleId
        );
    }

    [Fact]
    public void Configuration_validations_EMS()
    {
        Assert.Equal(3, EmsRules.ApprovalRuleViolations(0, 10, 5, "X", ["FINANCE"]).Count);
        Assert.Empty(EmsRules.ApprovalRuleViolations(1, 0, null, "FINANCE", ["FINANCE"]));
        Assert.Equal(3, EmsRules.RecurringViolations("WEEKLY", -1, Day(10), Day(5)).Count);
        Assert.Empty(EmsRules.IrtTableViolations([(0, 100, 0), (100, null, 10)]));
        Assert.Equal(5, EmsRules.IrtTableViolations([(50, 100, 0), (200, 300, 120)]).Count);
    }
}
