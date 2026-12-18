/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Platform.Files;

/// <summary>
/// Armazenamento dos ficheiros fora da base de dados (ADR-016): os metadados ficam em core.ATTACHMENT e o conteúdo
/// num diretório local (desenvolvimento) ou num armazenamento de objetos compatível com S3 (produção, mesma interface).
/// </summary>
public interface IFileStore
{
    Task SaveAsync(string key, byte[] bytes, CancellationToken ct);
    Task<byte[]?> ReadAsync(string key, CancellationToken ct);
}
