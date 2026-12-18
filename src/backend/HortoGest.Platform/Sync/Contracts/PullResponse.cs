/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Platform.Sync.Contracts;

public sealed record PullResponse(IReadOnlyList<PullChange> Changes, long NextSince, bool HasMore);
