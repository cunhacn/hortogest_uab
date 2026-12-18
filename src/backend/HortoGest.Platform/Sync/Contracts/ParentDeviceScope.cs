/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Platform.Sync.Contracts;

/// <summary>O registo pertence ao dispositivo se o registo-pai (<paramref name="ParentTable"/>, referido por <paramref name="Column"/>) tiver <paramref name="ParentDeviceColumn"/> = dispositivo.</summary>
public sealed record ParentDeviceScope(
    string Column,
    string ParentTable,
    string ParentDeviceColumn
);
