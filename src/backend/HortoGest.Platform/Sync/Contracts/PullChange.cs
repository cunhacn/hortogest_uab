/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;

namespace HortoGest.Platform.Sync.Contracts;

public sealed record PullChange(long ChgId, string Table, char Op, JsonObject Row);
