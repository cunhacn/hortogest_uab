/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Numerics;

namespace HortoGest.Domain.Shared;

/// <summary>Repartição de montantes inteiros (cêntimos) pelo método do maior resto (EMSR-007, EMSR-008).</summary>
public static class Apportion
{
    public static long[] ByWeights(long total, IReadOnlyList<long> weights)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(total);
        var sum = weights.Sum();
        if (weights.Count == 0 || sum <= 0)
            throw new ArgumentException("pesos inválidos", nameof(weights));

        var result = new long[weights.Count];
        var fracs = new (int Index, BigInteger Remainder, long Weight)[weights.Count];
        long allocated = 0;
        for (var i = 0; i < weights.Count; i++)
        {
            var num = (BigInteger)total * weights[i];
            result[i] = (long)(num / sum);
            fracs[i] = (i, num % sum, weights[i]);
            allocated += result[i];
        }
        var order = fracs
            .OrderByDescending(f => f.Remainder)
            .ThenByDescending(f => f.Weight)
            .ThenBy(f => f.Index)
            .ToArray();

        for (long r = total - allocated, k = 0; r > 0; r--, k = (k + 1) % order.Length)
            result[order[k].Index]++;
        return result;
    }
}
