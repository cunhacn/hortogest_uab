/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;

namespace HortoGest.Platform.Sync.Contracts;

/// <summary>Uma alteração feita no dispositivo (PLT-RF-007). <c>Base</c> traz os valores que o dispositivo conhecia (merge a três vias).</summary>
public sealed record SyncMutation(
    Guid MutationUid,
    string Table,
    string Key,
    char Op,
    int? BaseVersion,
    JsonObject Changed,
    JsonObject? Base,
    DateTime ClientAt
);
