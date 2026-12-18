/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Platform.Admin;

/// <summary>Fim de uma cópia de segurança: resultado, tamanho e mensagem de erro.</summary>
public sealed record BackupFinishRequest(bool Ok, long? SizeBytes, string? Message);
