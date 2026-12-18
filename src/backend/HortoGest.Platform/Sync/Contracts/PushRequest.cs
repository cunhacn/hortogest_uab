/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Platform.Sync.Contracts;

public sealed record PushRequest(
    Guid BatchUid,
    IReadOnlyList<SyncMutation> Mutations,
    int ProtocolVersion = 1,
    string? AppVersion = null
)
{
    /// <summary>Versão atual do protocolo: tratamento por classe (ADR-054, ADR-PLT-05).</summary>
    public const int Current = 2;
}
