/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Plt;

namespace HortoGest.Platform.Sync.Contracts;

public sealed record SyncValidationContext(
    HortoGestDbContext Db,
    Device Device,
    string Table,
    char Op,
    JsonObject? Before,
    JsonObject After
);
