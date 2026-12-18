/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Fss;

namespace HortoGest.Infrastructure.Data.Entities.Core;

/// <summary>
/// Contas bancárias — Contas bancárias de entidades ou empregados (substitui os campos de IBAN/BIC do relatório intermédio na entidade Sócios).
/// </summary>
public partial class BankAccount
{
    /// <summary>
    /// Identificador da conta.
    /// </summary>
    public int BkaId { get; set; }

    /// <summary>
    /// Entidade titular (preenchido se o titular for uma entidade).
    /// </summary>
    public int? BkaCpyId { get; set; }

    /// <summary>
    /// Empregado titular (preenchido se o titular for um empregado).
    /// </summary>
    public int? BkaEmpId { get; set; }

    /// <summary>
    /// Banco da conta.
    /// </summary>
    public int BkaBnkId { get; set; }

    /// <summary>
    /// IBAN validado pelo algoritmo mod-97 (ISO 13616). Em Angola tem 25 caracteres (AO06...).
    /// </summary>
    public string BkaIban { get; set; } = null!;

    /// <summary>
    /// Moeda da conta.
    /// </summary>
    public string BkaCurCode { get; set; } = null!;

    /// <summary>
    /// Conta preferencial para pagamentos/recebimentos.
    /// </summary>
    public bool BkaIsPrimary { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool BkaIsActive { get; set; }

    /// <summary>
    /// Data/hora (UTC) de criação do registo.
    /// </summary>
    public DateTime BkaCreatedAt { get; set; }

    /// <summary>
    /// Utilizador que criou o registo.
    /// </summary>
    public Guid? BkaCreatedBy { get; set; }

    /// <summary>
    /// Data/hora (UTC) da última alteração.
    /// </summary>
    public DateTime? BkaUpdatedAt { get; set; }

    /// <summary>
    /// Utilizador que fez a última alteração.
    /// </summary>
    public Guid? BkaUpdatedBy { get; set; }

    /// <summary>
    /// Versão da linha para controlo de concorrência otimista.
    /// </summary>
    public int BkaRowVersion { get; set; }

    public virtual Bank BkaBnk { get; set; } = null!;

    public virtual Company? BkaCpy { get; set; }

    public virtual Currency BkaCurCodeNavigation { get; set; } = null!;

    public virtual Employee? BkaEmp { get; set; }

    public virtual ICollection<CompanyPartner> CompanyPartner { get; set; } =
        new List<CompanyPartner>();

    public virtual ICollection<CompanySupplier> CompanySupplier { get; set; } =
        new List<CompanySupplier>();

    public virtual ICollection<ExpensePayment> ExpensePayment { get; set; } =
        new List<ExpensePayment>();

    public virtual ICollection<Payment> Payment { get; set; } = new List<Payment>();

    public virtual ICollection<ProfitDistributionShare> ProfitDistributionShare { get; set; } =
        new List<ProfitDistributionShare>();
}
