/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Security.Cryptography;

namespace HortoGest.Api.Tests.Support;

/// <summary>Palavras-passe geradas em cada execução dos testes: nenhuma credencial fica escrita no código.</summary>
public static class TestPassword
{
    /// <summary>Nova palavra-passe aleatória que cumpre as regras do Identity (maiúscula, minúscula, algarismo e símbolo).</summary>
    public static string New() =>
        $"Hg{Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant()}!9X";
}
