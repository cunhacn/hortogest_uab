/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Rules;

/// <summary>
/// Origem e motivo das alterações em curso (substitui as variáveis de sessão hortogest.change_source, rule_id e
/// change_reason dos antigos triggers). USER por omissão; SYNC na sincronização; RULE quando uma regra altera dados.
/// </summary>
public sealed class ChangeContext
{
    public string Source { get; set; } = "USER";
    public string? RuleId { get; set; }
    public string? Reason { get; set; }

    /// <summary>Marca as alterações feitas dentro do bloco como feitas pela regra indicada.</summary>
    public IDisposable AsRule(string ruleId)
    {
        var (s, r) = (Source, RuleId);
        Source = "RULE";
        RuleId = ruleId;
        return new Restore(() =>
        {
            Source = s;
            RuleId = r;
        });
    }

    /// <summary>
    /// Avisos das regras de dados (warn, ou error/errors com warnIf verdadeiro): não impedem a gravação; o serviço que gravou
    /// lê-os depois do SaveChanges (ex.: venda em contingência que excede o crédito → notificação ao Financeiro).
    /// </summary>
    public List<HortoGest.Domain.Shared.RuleViolation> Warnings { get; } = [];

    /// <summary>
    /// O documento de venda em gravação foi emitido em contingência (o POS entregou-o ao cliente sem rede): as regras
    /// comerciais passam a avisos ao Financeiro (FSS-RN-003). Indicado pelo serviço que emite, antes de gravar.
    /// </summary>
    public bool Contingency { get; set; }

    /// <summary>
    /// A gravação vem de um dispositivo no protocolo de sincronização v1 (ADR-054, temporário): as regras aceitam os dados
    /// no formato antigo (ex.: a justificação do risco vermelho escrita a bordo nas observações da partida, FPL-015).
    /// </summary>
    public bool LegacyV1 { get; set; }

    public void Clear()
    {
        Source = "USER";
        RuleId = null;
        Reason = null;
        Contingency = false;
        LegacyV1 = false;
        Warnings.Clear();
    }

    private sealed class Restore(Action a) : IDisposable
    {
        public void Dispose() => a();
    }
}
