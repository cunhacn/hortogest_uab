/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Domain.Shared;

namespace HortoGest.Domain.Fps;

/// <summary>Regras de domínio do planeamento e da execução das pescas (FPS).</summary>
public static class FishingRules
{
    public const string Planned = "PLANNED",
        Pending = "PENDING",
        InProgress = "IN_PROGRESS",
        Completed = "COMPLETED",
        Cancelled = "CANCELLED";

    private static readonly HashSet<(string, string)> Transitions =
    [
        (Planned, InProgress),
        (Planned, Pending),
        (Planned, Cancelled),
        (Pending, Planned),
        (Pending, Cancelled),
        (InProgress, Completed),
    ];

    /// <summary>FPS-STATE: PLANNED → IN_PROGRESS, PENDING ou CANCELLED; PENDING → PLANNED ou CANCELLED; IN_PROGRESS → COMPLETED.</summary>
    public static bool TransitionAllowed(string from, string to) =>
        Transitions.Contains((from, to));

    /// <summary>
    /// Estado da pesca derivado dos factos (ADR-053, igual à vista fps.vw_fishing_status): cancelamento, fim, partida e,
    /// sem nenhum deles, PENDING quando a embarcação não está num estado que permita pescar (FPL-005), senão PLANNED.
    /// </summary>
    public static string DeriveStatus(
        bool departed,
        bool completed,
        bool cancelled,
        bool vesselAllowsFishing
    ) =>
        cancelled ? Cancelled
        : completed ? Completed
        : departed ? InProgress
        : vesselAllowsFishing ? Planned
        : Pending;

    private static readonly int[] BeaufortLimits = [0, 1, 4, 7, 11, 17, 22, 28, 34, 41, 48, 56, 64];

    /// <summary>Força na escala de Beaufort (OMM, WMO-No. 8): limites inferiores em nós.</summary>
    public static int Beaufort(decimal knots)
    {
        if (knots < 0)
            throw new DomainException([new("FPL-015", "Velocidade do vento negativa.")]);
        var r = Math.Round(knots, MidpointRounding.AwayFromZero);
        return BeaufortLimits.Count(l => l <= r) - 1;
    }

    /// <summary>
    /// FPL-015: risco da janela [from, to] pelas previsões — o maior entre o vento e a rajada (Beaufort) e a altura das ondas.
    /// </summary>
    public static string WeatherRisk(
        IEnumerable<WeatherPoint> points,
        DateTime from,
        DateTime to,
        RiskThresholds t
    )
    {
        var within = points
            .Where(p => p.At >= from && p.At <= to)
            .Select(p => (Bf: Beaufort(Math.Max(p.Wind, p.Gust ?? 0)), p.Wave))
            .ToList();
        if (within.Any(p => p.Bf >= t.RedBeaufort || p.Wave >= t.RedWaveM))
            return "RED";
        if (within.Any(p => p.Bf >= t.AmberBeaufort || p.Wave >= t.AmberWaveM))
            return "AMBER";
        return "GREEN";
    }

    /// <summary>Avisos do risco ao planear (FPL-015).</summary>
    public static IReadOnlyList<RuleViolation> RiskWarnings(string? risk) =>
        risk switch
        {
            "RED" =>
            [
                new(
                    "FPL-015",
                    "Risco meteorológico vermelho na janela da pesca: iniciar exige autorização justificada do gestor."
                ),
            ],
            "AMBER" => [new("FPL-015", "Risco meteorológico amarelo na janela da pesca.")],
            _ => [],
        };

    /// <summary>FPL-015: com risco vermelho, iniciar exige a autorização registada do gestor.</summary>
    public static IReadOnlyList<RuleViolation> RiskViolations(
        string? risk,
        string? authorization
    ) =>
        risk == "RED" && string.IsNullOrEmpty(authorization)
            ? [new("FPL-015", "Risco meteorológico vermelho: registe a autorização do gestor.")]
            : [];

    private static int Rank(string? r) =>
        r?.ToUpperInvariant() switch
        {
            "RED" => 2,
            "AMBER" => 1,
            _ => 0,
        };

    /// <summary>
    /// Alerta de agravamento (FPL-015): a pesca está em curso ou parte dentro de leadHours e o risco passa a vermelho ou sobe
    /// de nível (GREEN &lt; AMBER &lt; RED).
    /// </summary>
    public static bool WeatherAlert(
        string? previous,
        string current,
        string status,
        DateTime departure,
        decimal leadHours,
        DateTime now
    )
    {
        var within = status == InProgress || departure <= now.AddHours((double)leadHours);
        int? prev = previous is null ? null : Rank(previous);
        var cur = Rank(current);
        return within && ((cur == 2 && prev != 2) || (prev is not null && cur > prev));
    }

    /// <summary>FPL-013 e FPL-011: mestre presente, tripulação mínima, presenças confirmadas e lotação.</summary>
    public static IReadOnlyList<RuleViolation> StartViolations(
        IReadOnlyList<CrewPresence> crew,
        int visitors,
        int? capacity,
        int minCrew
    )
    {
        var present = crew.Where(c => c.Present == true).ToList();
        var v = new List<RuleViolation>();
        if (!present.Any(c => c.CanBeMaster))
            v.Add(new("FPL-013", "Não há mestre presente a bordo."));
        if (present.Count < minCrew)
            v.Add(
                new(
                    "FPL-013",
                    $"Tripulação presente ({present.Count}) abaixo do mínimo ({minCrew})."
                )
            );
        if (crew.Any(c => c.Present is null))
            v.Add(new("FPL-013", "Existem presenças por confirmar."));
        if (capacity is { } cap && present.Count + visitors > cap)
            v.Add(new("FPL-011", $"Lotação excedida ({present.Count + visitors} > {cap})."));
        return v;
    }

    /// <summary>FPL-014: leitura final de combustível, produção registada (pode ser 0) e regresso depois da partida.</summary>
    public static IReadOnlyList<RuleViolation> FinishViolations(
        decimal? finalFuel,
        bool productionRecorded,
        DateTime? departure,
        DateTime? returnAt
    )
    {
        var v = new List<RuleViolation>();
        if (finalFuel is null or < 0)
            v.Add(new("FPL-014", "Falta a leitura final de combustível."));
        if (!productionRecorded)
            v.Add(new("FPL-014", "Falta o registo da produção estimada (pode ser 0)."));
        if (departure is null || returnAt is null || returnAt <= departure)
            v.Add(new("FPL-014", "A hora de regresso tem de ser posterior à partida."));
        return v;
    }

    /// <summary>
    /// FPL-020: volume = capacidade × enchimento (3 casas), peso = volume × densidade (1 casa), caixas = peso ÷ caixa nominal
    /// (1 casa); arredondamento bancário.
    /// </summary>
    public static TankEstimate Tank(
        decimal volumeM3,
        decimal fillPercent,
        decimal kgPerM3,
        decimal boxKg
    )
    {
        if (fillPercent is < 0 or > 100)
            throw new DomainException([
                new("FPL-020", "O enchimento tem de estar entre 0 e 100%."),
            ]);
        var vol = Math.Round(volumeM3 * fillPercent / 100, 3, MidpointRounding.ToEven);
        var kg = Math.Round(vol * kgPerM3, 1, MidpointRounding.ToEven);
        return new(vol, kg, boxKg > 0 ? Math.Round(kg / boxKg, 1, MidpointRounding.ToEven) : 0);
    }

    /// <summary>FPL-008 e FPL-009: um sócio uma só quota ativa, quotas entre 0 e 100 e soma de 100 %.</summary>
    public static IReadOnlyList<RuleViolation> ShareholdingViolations(
        IReadOnlyList<Shareholding> shares
    )
    {
        var active = shares.Where(s => s.Active).ToList();
        var v = new List<RuleViolation>();
        foreach (var g in active.GroupBy(s => s.Partner).Where(g => g.Count() > 1))
            v.Add(new("FPL-008", $"O sócio {g.Key} tem mais do que uma quota ativa."));
        foreach (var s in active.Where(s => s.Percent <= 0 || s.Percent > 100))
            v.Add(new("FPL-009", $"Quota inválida ({s.Percent.Normalize()}%)."));
        var total = Math.Round(active.Sum(s => s.Percent), 4);
        if (active.Count > 0 && total != 100)
            v.Add(
                new("FPL-009", $"A soma das quotas ativas é {total.Normalize()}% (deve ser 100%).")
            );
        return v;
    }
}
