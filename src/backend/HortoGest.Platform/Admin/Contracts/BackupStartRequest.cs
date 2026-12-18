/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Platform.Admin;

/// <summary>Início de uma cópia de segurança (local de armazenamento).</summary>
public sealed record BackupStartRequest(string Location);
