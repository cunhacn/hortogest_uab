/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Fss;

namespace HortoGest.Infrastructure.Data.Entities.Core;

/// <summary>
/// Empresas / Entidades — Entidades (empresas ou indivíduos) que podem ser proprietários, operadores, sócios, fornecedores ou compradores institucionais. Generalização das funções específicas.
/// </summary>
public partial class Company
{
    /// <summary>
    /// Identificador da entidade.
    /// </summary>
    public int CpyId { get; set; }

    /// <summary>
    /// Tipo de entidade: O = organização, P = pessoa singular.
    /// </summary>
    public char CpyPartyType { get; set; }

    /// <summary>
    /// Nome comercial ou nome da pessoa.
    /// </summary>
    public string CpyName { get; set; } = null!;

    /// <summary>
    /// Denominação social completa (para documentos fiscais).
    /// </summary>
    public string? CpyLegalName { get; set; }

    /// <summary>
    /// Número de Identificação Fiscal (NIF) atribuído pela AGT ou administração fiscal estrangeira.
    /// </summary>
    public string? CpyTaxId { get; set; }

    /// <summary>
    /// País da sede/residência fiscal.
    /// </summary>
    public string CpyCtrCode { get; set; } = null!;

    /// <summary>
    /// Província/região (ISO 3166-2).
    /// </summary>
    public string? CpySubCode { get; set; }

    /// <summary>
    /// Morada (rua, número, bairro).
    /// </summary>
    public string? CpyAddressLine { get; set; }

    /// <summary>
    /// Localidade/município.
    /// </summary>
    public string? CpyCity { get; set; }

    /// <summary>
    /// Código postal (quando aplicável).
    /// </summary>
    public string? CpyPostalCode { get; set; }

    /// <summary>
    /// Telefone em formato internacional E.164 (ex.: +244923000000).
    /// </summary>
    public string? CpyPhone { get; set; }

    /// <summary>
    /// Endereço de correio eletrónico.
    /// </summary>
    public string? CpyEmail { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool CpyIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime CpyCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? CpyCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? CpyUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? CpyUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int CpyRowVersion { get; set; }

    public virtual ICollection<BankAccount> BankAccount { get; set; } = new List<BankAccount>();

    public virtual ICollection<Boats> Boats { get; set; } = new List<Boats>();

    public virtual ICollection<Buyer> Buyer { get; set; } = new List<Buyer>();

    public virtual ICollection<CompanyOperator> CompanyOperator { get; set; } =
        new List<CompanyOperator>();

    public virtual CompanyOwner? CompanyOwner { get; set; }

    public virtual CompanyPartner? CompanyPartner { get; set; }

    public virtual CompanySupplier? CompanySupplier { get; set; }

    public virtual Country CpyCtrCodeNavigation { get; set; } = null!;

    public virtual AdminSubdivision? CpySubCodeNavigation { get; set; }

    public virtual ICollection<VesselMaintenanceEvent> VesselMaintenanceEvent { get; set; } =
        new List<VesselMaintenanceEvent>();
}
