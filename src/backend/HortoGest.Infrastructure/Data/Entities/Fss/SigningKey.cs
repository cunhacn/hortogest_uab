/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fss;

/// <summary>
/// Chaves de assinatura — Metadados das chaves RSA (contribuinte e produtor de software). As chaves privadas residem num cofre/HSM, nunca na base de dados.
/// </summary>
public partial class SigningKey
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int SgkId { get; set; }

    /// <summary>
    /// Finalidade.
    /// </summary>
    public string SgkPurpose { get; set; } = null!;

    /// <summary>
    /// Versão da chave.
    /// </summary>
    public short SgkKeyVersion { get; set; }

    /// <summary>
    /// Chave pública em PEM.
    /// </summary>
    public string SgkPublicKeyPem { get; set; } = null!;

    /// <summary>
    /// Referência da chave privada no cofre de segredos/HSM.
    /// </summary>
    public string SgkVaultKeyRef { get; set; } = null!;

    /// <summary>
    /// Início de utilização.
    /// </summary>
    public DateTime SgkValidFrom { get; set; }

    /// <summary>
    /// Revogação (chave comprometida ou substituída).
    /// </summary>
    public DateTime? SgkRevokedAt { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime SgkCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? SgkCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? SgkUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? SgkUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int SgkRowVersion { get; set; }
}
