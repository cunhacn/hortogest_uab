/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json;
using HortoGest.Domain.Emd;
using HortoGest.Domain.Shared;
using Xunit;

namespace HortoGest.Domain.Tests;

/// <summary>
/// O que continua em C#: identificadores, repartição ao cêntimo, indicadores e a integridade fiscal (assinatura e cadeia —
/// paridade com o POS). Os cálculos e as regras de negócio do domínio estão em DomainRulesTests.
/// </summary>
public class SharedVectorTests
{
    internal static readonly JsonElement V = JsonDocument
        .Parse(
            File.ReadAllText(
                Path.Combine(AppContext.BaseDirectory, "vectors", "domain-vectors.json")
            )
        )
        .RootElement;

    [Fact]
    public void Imo_and_iban_vectors()
    {
        foreach (var s in V.GetProperty("imo").GetProperty("valid").EnumerateArray())
            Assert.True(Identifiers.IsValidImo(s.GetString()), s.GetString());
        foreach (var s in V.GetProperty("imo").GetProperty("invalid").EnumerateArray())
            Assert.False(Identifiers.IsValidImo(s.GetString()), s.GetString());
        foreach (var s in V.GetProperty("iban").GetProperty("valid").EnumerateArray())
            Assert.True(Identifiers.IsValidIban(s.GetString()), s.GetString());
        foreach (var s in V.GetProperty("iban").GetProperty("invalid").EnumerateArray())
            Assert.False(Identifiers.IsValidIban(s.GetString()), s.GetString());
    }

    [Fact]
    public void Apportion_preserves_total()
    {
        foreach (var c in V.GetProperty("apportion").EnumerateArray())
        {
            var weights = c.GetProperty("weights")
                .EnumerateArray()
                .Select(x => x.GetInt64())
                .ToList();
            var expected = c.GetProperty("result")
                .EnumerateArray()
                .Select(x => x.GetInt64())
                .ToArray();
            var result = Apportion.ByWeights(c.GetProperty("total").GetInt64(), weights);
            Assert.Equal(expected, result);
        }
    }

    [Fact]
    public void Kpis()
    {
        Assert.Null(Kpi.Cpue(100, 0));
        var (m, pct) = Kpi.Margin(80_000_000, 57_000_000);
        Assert.Equal(23_000_000L, m);
        Assert.Equal(0.2875, pct!.Value, 6);
        Assert.Equal(10.0, Kpi.Dso(1_000_000, 3_000_000, 30)!.Value, 6);
        Assert.Equal(KpiState.Critical, Kpi.State(0.10, true, 0.20, 0.15));
        Assert.Equal(KpiState.Warning, Kpi.State(25, false, 20, 30));
    }

    /// <summary>A cadeia de integridade calculada no POS (TypeScript) tem de coincidir com a do servidor (FSSR-004/005).</summary>
    [Fact]
    public void Chain_hash_parity_with_pos_and_jws_roundtrip()
    {
        foreach (var c in SharedVectorTests.V.GetProperty("chainHash").EnumerateArray())
        {
            var d = c.GetProperty("doc");
            var t = d.GetProperty("totals");
            var signable = HortoGest.Domain.Fss.DocumentSigning.Signable(
                d.GetProperty("documentNo").GetString()!,
                d.GetProperty("taxId").GetString()!,
                d.GetProperty("type").GetString()!,
                DateOnly.Parse(d.GetProperty("date").GetString()!),
                d.GetProperty("customerTaxId").GetString(),
                "AO",
                d.GetProperty("customerName").GetString()!,
                new HortoGest.Domain.Fss.DocumentTotals(
                    t.GetProperty("netTotal").GetInt64(),
                    t.GetProperty("taxPayable").GetInt64(),
                    t.GetProperty("grossTotal").GetInt64()
                )
            );
            Assert.Equal(
                c.GetProperty("hash").GetString(),
                HortoGest.Domain.Fss.DocumentSigning.ChainHash(
                    c.GetProperty("previous").GetString()!,
                    signable
                )
            );
        }
        using var rsa = System.Security.Cryptography.RSA.Create(2048);
        var jws = HortoGest.Domain.Fss.DocumentSigning.SignJws("""{"documentNo":"FR X/1"}""", rsa);
        Assert.True(HortoGest.Domain.Fss.DocumentSigning.VerifyJws(jws, rsa));
        Assert.Equal(
            """{"documentNo":"FR X/1"}""",
            HortoGest.Domain.Fss.DocumentSigning.PayloadOf(jws)
        );
        // adulterar um carácter a meio da assinatura (trocar os 2 últimos por "AA" coincidia com o original em ~1/256 das chaves)
        var k = jws.Length - 20;
        var tampered = jws[..k] + (jws[k] == 'A' ? 'B' : 'A') + jws[(k + 1)..];
        Assert.False(HortoGest.Domain.Fss.DocumentSigning.VerifyJws(tampered, rsa));
    }
}
