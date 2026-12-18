/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Fps;

namespace HortoGest.Infrastructure.Data.Entities.Ems;

/// <summary>
/// Quotas da distribuição — Montante atribuído a cada sócio segundo a quota em vigor no período (snapshot).
/// </summary>
public partial class ProfitDistributionShare
{
    /// <summary>
    /// Identificador.
    /// </summary>
    public int PdhId { get; set; }

    /// <summary>
    /// Distribuição.
    /// </summary>
    public int PdhPdsId { get; set; }

    /// <summary>
    /// Sócio.
    /// </summary>
    public int PdhCppId { get; set; }

    /// <summary>
    /// Quota usada no cálculo.
    /// </summary>
    public decimal PdhSharePercent { get; set; }

    /// <summary>
    /// Montante atribuído.
    /// </summary>
    public decimal PdhAmountAoa { get; set; }

    /// <summary>
    /// Data do pagamento.
    /// </summary>
    public DateTime? PdhPaidAt { get; set; }

    /// <summary>
    /// Conta de destino.
    /// </summary>
    public int? PdhBkaId { get; set; }

    /// <summary>
    /// Referência da transferência.
    /// </summary>
    public string? PdhReference { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime PdhCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? PdhCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? PdhUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? PdhUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int PdhRowVersion { get; set; }

    public virtual BankAccount? PdhBka { get; set; }

    public virtual CompanyPartner PdhCpp { get; set; } = null!;

    public virtual ProfitDistribution PdhPds { get; set; } = null!;
}
