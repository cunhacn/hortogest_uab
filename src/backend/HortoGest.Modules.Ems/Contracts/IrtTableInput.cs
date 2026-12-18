/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Ems.Contracts;

public sealed record IrtTableInput(DateOnly ValidFrom, IReadOnlyList<IrtBracketInput> Brackets);
