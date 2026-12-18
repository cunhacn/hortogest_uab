/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json;
using HortoGest.Domain.Ems;
using HortoGest.Domain.Fps;
using HortoGest.Domain.Fss;
using HortoGest.Domain.Shared;
using Xunit;

namespace HortoGest.Domain.Tests;

/// <summary>
/// Cálculos e regras do domínio em C# (FPS, FSS, EMS) contra os vetores partilhados com o TypeScript
/// (tests/vectors/domain-vectors.json): o POS e o tablet sem rede usam as mesmas fórmulas (src/domain-ts).
/// </summary>
public class DomainVectorTests
{
    private static readonly JsonElement V = SharedVectorTests.V;

    private static long L(JsonElement e, string p) => (long)e.GetProperty(p).GetDecimal();

    private static decimal M(JsonElement e, string p) => e.GetProperty(p).GetDecimal();

    private static IReadOnlyList<IrtBracketSpec> IrtTable() =>
        V.GetProperty("irtTable2026")
            .EnumerateArray()
            .Select(b => new IrtBracketSpec(
                L(b, "lower"),
                b.GetProperty("upper").ValueKind == JsonValueKind.Null ? null : L(b, "upper"),
                L(b, "fixed"),
                (int)L(b, "rate_bp"),
                L(b, "excess")
            ))
            .ToList();

    [Fact]
    public void Tax_beaufort_crew_share_and_document_number()
    {
        foreach (var c in V.GetProperty("taxCeil").EnumerateArray())
            Assert.Equal(L(c, "tax"), Invoicing.TaxCeil(L(c, "net"), M(c, "percent")));
        foreach (var c in V.GetProperty("beaufort").EnumerateArray())
            Assert.Equal((int)L(c, "force"), FishingRules.Beaufort(M(c, "kn")));
        foreach (var c in V.GetProperty("crewSharePool").EnumerateArray())
            Assert.Equal(
                L(c, "pool"),
                EmsRules.CrewSharePool(L(c, "netRevenue"), L(c, "commonCosts"), M(c, "crewPercent"))
            );
        foreach (var c in V.GetProperty("documentNo").EnumerateArray())
            Assert.Equal(
                c.GetProperty("documentNo").GetString(),
                Invoicing.DocumentNo(
                    c.GetProperty("type").GetString()!,
                    c.GetProperty("series").GetString()!,
                    L(c, "number")
                )
            );
        Assert.Equal(
            "FSSR-004",
            Assert
                .Throws<DomainException>(() => Invoicing.DocumentNo("FT", "A B", 1))
                .Violations[0]
                .RuleId
        );
        foreach (var c in V.GetProperty("apportion").EnumerateArray())
            Assert.Equal(
                c.GetProperty("result").EnumerateArray().Select(x => x.GetInt64()).ToArray(),
                EmsRules.CrewShareSplit(
                    L(c, "total"),
                    c.GetProperty("weights")
                        .EnumerateArray()
                        .Select(w => w.GetDecimal() / 100)
                        .ToList()
                )
            );
    }

    [Fact]
    public void Tanks_and_fishing_start()
    {
        foreach (var c in V.GetProperty("tankEstimate").EnumerateArray())
        {
            var r = FishingRules.Tank(
                M(c, "volumeM3"),
                M(c, "fillPercent"),
                M(c, "kgPerM3"),
                M(c, "boxKg")
            );
            Assert.Equal(
                (M(c, "vol"), M(c, "kg"), M(c, "boxes")),
                (r.VolumeM3, r.WeightKg, r.Boxes)
            );
        }
        foreach (var c in V.GetProperty("fishingStart").EnumerateArray())
        {
            var crew = c.GetProperty("crew")
                .EnumerateArray()
                .Select(x => new CrewPresence(
                    x[0].GetInt32(),
                    x[1].GetBoolean(),
                    x[2].ValueKind == JsonValueKind.Null ? null : x[2].GetBoolean()
                ))
                .ToList();
            var ids = FishingRules
                .StartViolations(
                    crew,
                    c.GetProperty("visitors").GetInt32(),
                    c.GetProperty("capacity").GetInt32(),
                    c.GetProperty("minCrew").GetInt32()
                )
                .Select(v => v.RuleId)
                .Distinct()
                .ToList();
            Assert.Equal(
                c.GetProperty("rules").EnumerateArray().Select(x => x.GetString()!).ToList(),
                ids
            );
        }
    }

    [Fact]
    public void Irt_payslip_and_profit_split()
    {
        var table = IrtTable();
        foreach (var c in V.GetProperty("irt2026").EnumerateArray())
            Assert.Equal(L(c, "irt"), EmsRules.Irt(L(c, "taxable"), table));
        foreach (var c in V.GetProperty("payslip2026").EnumerateArray())
        {
            var r = EmsRules.PayslipOf(L(c, "gross"), L(c, "openAdvances"), table, 3, 8);
            Assert.Equal(
                (
                    L(c, "inssEmployee"),
                    L(c, "inssEmployer"),
                    L(c, "taxable"),
                    L(c, "irt"),
                    L(c, "advances"),
                    L(c, "net")
                ),
                (r.InssEmployee, r.InssEmployer, r.Taxable, r.Irt, r.Advances, r.Net)
            );
        }
        foreach (var c in V.GetProperty("profitSplit").EnumerateArray())
            Assert.Equal(
                c.GetProperty("amounts").EnumerateArray().Select(x => x.GetInt64()).ToArray(),
                EmsRules.ProfitSplit(
                    L(c, "distributable"),
                    c.GetProperty("shares").EnumerateArray().Select(x => x.GetDecimal()).ToList()
                )
            );
        Assert.Equal(
            "FPL-009",
            Assert
                .Throws<DomainException>(() => EmsRules.ProfitSplit(100, [50m, 40m]))
                .Violations[0]
                .RuleId
        );
    }
}
