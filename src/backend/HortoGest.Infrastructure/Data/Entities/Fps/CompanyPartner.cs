/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Ems;

namespace HortoGest.Infrastructure.Data.Entities.Fps;

/// <summary>
/// Sócios — Especialização de Empresas: sócios/acionistas de embarcações. Dados bancários movidos para BANK_ACCOUNT.
/// </summary>
public partial class CompanyPartner
{
    /// <summary>
    /// Identificador do sócio.
    /// </summary>
    public int CppId { get; set; }

    /// <summary>
    /// Entidade (pessoa ou empresa).
    /// </summary>
    public int CppCpyId { get; set; }

    /// <summary>
    /// Nome do representante legal (quando o sócio é uma empresa).
    /// </summary>
    public string? CppRepresentativeName { get; set; }

    /// <summary>
    /// Conta bancária para pagamento de dividendos.
    /// </summary>
    public int? CppDefaultBkaId { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool CppIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime CppCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? CppCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? CppUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? CppUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int CppRowVersion { get; set; }

    public virtual Company CppCpy { get; set; } = null!;

    public virtual BankAccount? CppDefaultBka { get; set; }

    public virtual ICollection<ProfitDistributionShare> ProfitDistributionShare { get; set; } =
        new List<ProfitDistributionShare>();

    public virtual ICollection<VesselPartners> VesselPartners { get; set; } =
        new List<VesselPartners>();

    public virtual ICollection<VesselPartnersHistory> VesselPartnersHistoryVphCounterpartyCpp { get; set; } =
        new List<VesselPartnersHistory>();

    public virtual ICollection<VesselPartnersHistory> VesselPartnersHistoryVphCpp { get; set; } =
        new List<VesselPartnersHistory>();
}
