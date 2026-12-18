/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Shared;

/// <summary>Registo inexistente (404). Não é uma regra de negócio.</summary>
public sealed class NotFoundException(string message) : Exception(message);
