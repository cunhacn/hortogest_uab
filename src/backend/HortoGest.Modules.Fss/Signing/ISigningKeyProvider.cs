/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fss.Signing;

/// <summary>
/// Acesso às chaves de assinatura (ADR-010): a chave do contribuinte (jwsDocumentSignature) e a do produtor de software
/// (jwsSoftwareSignature). Em produção a implementação delega num cofre/HSM; as chaves nunca chegam ao POS.
/// </summary>
public interface ISigningKeyProvider
{
    Task<SigningMaterial> GetAsync(string purpose, CancellationToken ct = default);
}
