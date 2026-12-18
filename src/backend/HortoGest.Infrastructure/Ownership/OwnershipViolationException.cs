/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Ownership;

/// <summary>Um serviço tentou gravar uma entidade de que não é dono (erro de programação, não de negócio).</summary>
public sealed class OwnershipViolationException(string message)
    : InvalidOperationException(message);
