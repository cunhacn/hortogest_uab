/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Platform.Http.Contracts;

/// <summary>Resultado paginado simples.</summary>
public sealed record Page<T>(IReadOnlyList<T> Items, int Total);
