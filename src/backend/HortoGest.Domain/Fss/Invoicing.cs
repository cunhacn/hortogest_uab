/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;

namespace HortoGest.Domain.Fss;

/// <summary>
/// Cálculos da faturação certificável AGT (Decreto Presidencial n.º 71/25, especificação «Faturação Eletrónica») e da
/// política de crédito às peixeiras (FSSR-001…003, 006, 007, 009, 011, 012, 013). Valores em cêntimos (1 Kz = 100),
/// aritmética inteira. O POS sem rede usa as mesmas fórmulas (src/domain-ts).
/// </summary>
public static class Invoicing
{
    private static long RoundAway(decimal x) => (long)Math.Round(x, MidpointRounding.AwayFromZero);

    /// <summary>Imposto = ⌈ líquido × taxa ⌉ ao cêntimo, com a taxa em 4 casas decimais (taxContribution).</summary>
    public static long TaxCeil(long net, decimal percent)
    {
        var num = (decimal)net * RoundAway(percent * 10000);
        return (long)Math.Ceiling(num / 1_000_000m);
    }

    /// <summary>
    /// Linha: bruto = quantidade × preço base (ao cêntimo), líquido = bruto − desconto, preço unitário = líquido ÷ quantidade,
    /// imposto ao cêntimo superior (0 nas linhas isentas).
    /// </summary>
    public static LineResult Line(
        decimal quantity,
        long unitPriceBase,
        long discount,
        decimal taxPercent,
        string taxCode
    )
    {
        if (quantity <= 0)
            throw new DomainException([new("FSSR-010", "A quantidade tem de ser positiva.")]);
        if (discount < 0)
            throw new DomainException([new("FSSR-010", "O desconto não pode ser negativo.")]);
        var net = RoundAway(quantity * unitPriceBase) - discount;
        if (net < 0)
            throw new DomainException([
                new("FSSR-010", "O desconto é superior ao valor da linha."),
            ]);
        return new(RoundAway(net / quantity), net, taxCode == "ISE" ? 0 : TaxCeil(net, taxPercent));
    }

    /// <summary>FSSR-013: linha isenta com motivo; linha tributada com taxa.</summary>
    public static IReadOnlyList<RuleViolation> LineViolations(
        string? taxCode,
        decimal taxPercent,
        string? exemptionCode
    ) =>
        taxCode == "ISE" && string.IsNullOrEmpty(exemptionCode)
            ? [new("FSSR-013", "Linha isenta sem código de motivo de isenção.")]
        : taxCode != "ISE" && taxPercent <= 0 ? [new("FSSR-013", "Taxa de imposto em falta.")]
        : [];

    /// <summary>Totais do documento: soma dos líquidos e dos impostos das linhas.</summary>
    public static DocumentTotals Totals(IEnumerable<LineResult> lines)
    {
        var l = lines.ToList();
        long net = l.Sum(x => x.NetCents),
            tax = l.Sum(x => x.TaxCents);
        return new(net, tax, net + tax);
    }

    /// <summary>Número do documento (SAF-T/AGT): «&lt;tipo&gt; &lt;série&gt;/&lt;número&gt;», 8 a 60 caracteres; a série não tem espaços nem «/».</summary>
    public static string DocumentNo(string docType, string series, long number)
    {
        if (number <= 0)
            throw new DomainException([new("FSSR-004", "Número de documento inválido.")]);
        if (series.Contains(' ') || series.Contains('/'))
            throw new DomainException([new("FSSR-004", "Código de série inválido.")]);
        var s = $"{docType} {series}/{number}";
        return s.Length is >= 8 and <= 60
            ? s
            : throw new DomainException([
                new("FSSR-004", "O número do documento deve ter entre 8 e 60 caracteres."),
            ]);
    }

    /// <summary>
    /// Venda a crédito (FSSR-001, 002, 003, 012): comprador autorizado e ativo, identificado, sem faturas vencidas há mais de
    /// <paramref name="blockDays"/> dias e dentro do limite (<paramref name="limit"/> e <paramref name="amount"/> em cêntimos).
    /// </summary>
    public static IReadOnlyList<RuleViolation> CreditSaleViolations(
        bool authorized,
        long limit,
        bool active,
        bool identified,
        IReadOnlyList<OpenItem> items,
        long amount,
        DateOnly today,
        int blockDays
    )
    {
        var open = items.Sum(i => i.Open);
        var v = new List<RuleViolation>();
        
        if (!authorized || !active)
            v.Add(new("FSSR-001", "Comprador não autorizado a comprar a crédito."));

        if (!identified)
            v.Add(new("FSSR-012", "Vendas a crédito exigem NIF ou documento de identificação."));

        if (items.Any(i => today.DayNumber - i.Due.DayNumber > blockDays))
            v.Add(new("FSSR-003", $"Existem faturas vencidas há mais de {blockDays} dias."));

        if (open + amount > limit)
            v.Add(
                new(
                    "FSSR-002",
                    $"Limite de crédito excedido (disponível {((limit - open) / 100m).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} Kz)."
                )
            );
        return v;
    }

    /// <summary>
    /// FSSR-009: imputação FIFO de um recebimento — pelo vencimento mais antigo (e depois pela data do documento), nunca
    /// acima do valor em dívida.
    /// </summary>
    public static (IReadOnlyList<Allocation> Allocations, long Unallocated) AllocateFifo(
        long amount,
        IEnumerable<OpenItem> items
    )
    {
        if (amount <= 0)
            throw new DomainException([new("FSSR-009", "O recebimento tem de ser positivo.")]);
        var left = amount;
        var allocs = new List<Allocation>();
        foreach (var i in items.OrderBy(i => i.Due).ThenBy(i => i.DocumentDate))
        {
            var a = Math.Min(left, i.Open);
            if (a <= 0)
                continue;
            allocs.Add(new(i.Uid, a));
            left -= a;
        }
        return (allocs, left);
    }

    /// <summary>FSSR-007: saídas de caixas de um lote até ao desembarcado.</summary>
    public static IReadOnlyList<RuleViolation> MovementViolations(
        decimal landed,
        decimal moved,
        decimal boxes
    ) =>
        boxes <= 0 ? [new("FSSR-007", "A quantidade tem de ser positiva.")]
        : moved + boxes > landed
            ?
            [
                new(
                    "FSSR-007",
                    $"Saídas ({(moved + boxes).Normalize()}) excedem o desembarcado ({landed.Normalize()})."
                ),
            ]
        : [];

    /// <summary>FSSR-005: o hash da cadeia do dispositivo tem de coincidir com o do servidor (aviso: o documento já foi entregue).</summary>
    public static IReadOnlyList<RuleViolation> ChainViolations(
        string? deviceHash,
        string serverHash,
        string documentNo
    ) =>
        !string.IsNullOrEmpty(deviceHash) && deviceHash != serverHash
            ?
            [
                new(
                    "FSSR-005",
                    $"A cadeia de integridade do dispositivo não coincide com a do servidor em {documentNo}."
                ),
            ]
            : [];

    /// <summary>FSSR-006: abaixo do preço mínimo só com autorização do supervisor (cêntimos).</summary>
    public static IReadOnlyList<RuleViolation> PriceViolations(
        long unitPrice,
        long? minPrice,
        bool supervisorApproved
    ) =>
        minPrice is { } min && unitPrice < min && !supervisorApproved
            ? [new("FSSR-006", "Preço abaixo do mínimo exige autorização do supervisor.")]
            : [];

    /// <summary>FSSR-011: esperado = fundo + entradas − saídas; diferença = contado − esperado; acima da tolerância exige justificação.</summary>
    public static CashClose CloseCash(
        long opening,
        IEnumerable<long> cashIn,
        IEnumerable<long> cashOut,
        long counted,
        long tolerance
    )
    {
        var expected = opening + cashIn.Sum() - cashOut.Sum();
        return new(expected, counted - expected, Math.Abs(counted - expected) > tolerance);
    }
}
