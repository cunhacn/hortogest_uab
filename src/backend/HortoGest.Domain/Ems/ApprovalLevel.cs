/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Domain.Ems;

/// <summary>Nível de aprovação exigido: o papel que o aprova.</summary>
public sealed record ApprovalLevel(int Level, string Role);
