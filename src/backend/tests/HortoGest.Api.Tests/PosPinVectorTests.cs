/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Api.Tests;

/// <summary>Paridade do PIN de supervisor: o mesmo vetor é verificado em TypeScript puro no POS (domain-ts/test/crypto.test.ts).</summary>
public sealed class PosPinVectorTests
{
    private const string Pin1357 =
        "pbkdf2-sha256$20000$AAECAwQFBgcICQoLDA0ODw==$e+80Ql8FSFADEmkDKxBpl+0Hy1W1ma9GKqGakTdYgJo=";

    [Fact]
    public void Shared_vector_verifies_and_new_hashes_roundtrip()
    {
        Assert.True(HortoGest.Platform.Security.PosPin.Verify("1357", Pin1357));
        Assert.False(HortoGest.Platform.Security.PosPin.Verify("1358", Pin1357));
        var h = HortoGest.Platform.Security.PosPin.Hash("2468");
        Assert.StartsWith("pbkdf2-sha256$20000$", h);
        Assert.True(HortoGest.Platform.Security.PosPin.Verify("2468", h));
        Assert.Throws<ArgumentException>(() => HortoGest.Platform.Security.PosPin.Hash("12a4"));
    }
}
