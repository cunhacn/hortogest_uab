/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data.Entities.Ems;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Fss;

namespace HortoGest.Infrastructure.Data.Entities.Core;

/// <summary>
/// Moedas — Moedas usadas em custos, vendas e câmbios. Por defeito as vendas são feitas em AOA.
/// </summary>
public partial class Currency
{
    /// <summary>
    /// Código alfabético ISO 4217 (ex.: AOA, EUR, USD).
    /// </summary>
    public string CurCode { get; set; } = null!;

    /// <summary>
    /// Código numérico ISO 4217 (ex.: 973 para AOA).
    /// </summary>
    public string? CurNumericCode { get; set; }

    /// <summary>
    /// Nome da moeda.
    /// </summary>
    public string CurName { get; set; } = null!;

    /// <summary>
    /// Número de casas decimais da moeda (ISO 4217).
    /// </summary>
    public short CurMinorUnit { get; set; }

    /// <summary>
    /// Símbolo para apresentação (ex.: Kz, €).
    /// </summary>
    public string? CurSymbol { get; set; }

    /// <summary>
    /// Indica se o registo está ativo (desativação lógica para auditoria).
    /// </summary>
    public bool CurIsActive { get; set; }

    public virtual ICollection<BankAccount> BankAccount { get; set; } = new List<BankAccount>();

    public virtual ICollection<Employee> Employee { get; set; } = new List<Employee>();

    public virtual ICollection<ExchangeRate> ExchangeRateExrFromCurCodeNavigation { get; set; } =
        new List<ExchangeRate>();

    public virtual ICollection<ExchangeRate> ExchangeRateExrToCurCodeNavigation { get; set; } =
        new List<ExchangeRate>();

    public virtual ICollection<Expense> Expense { get; set; } = new List<Expense>();

    public virtual ICollection<FishingSupportBoats> FishingSupportBoats { get; set; } =
        new List<FishingSupportBoats>();

    public virtual ICollection<Payment> Payment { get; set; } = new List<Payment>();

    public virtual ICollection<ProductPrice> ProductPrice { get; set; } = new List<ProductPrice>();

    public virtual ICollection<RecurringExpense> RecurringExpense { get; set; } =
        new List<RecurringExpense>();

    public virtual ICollection<SalesDocument> SalesDocument { get; set; } =
        new List<SalesDocument>();

    public virtual ICollection<Vessel> Vessel { get; set; } = new List<Vessel>();

    public virtual ICollection<VesselCertificate> VesselCertificate { get; set; } =
        new List<VesselCertificate>();

    public virtual ICollection<VesselEquipment> VesselEquipment { get; set; } =
        new List<VesselEquipment>();

    public virtual ICollection<VesselEvents> VesselEvents { get; set; } = new List<VesselEvents>();

    public virtual ICollection<VesselMaintenanceEventDetails> VesselMaintenanceEventDetails { get; set; } =
        new List<VesselMaintenanceEventDetails>();

    public virtual ICollection<VesselPartners> VesselPartners { get; set; } =
        new List<VesselPartners>();

    public virtual ICollection<VesselPartnersHistory> VesselPartnersHistory { get; set; } =
        new List<VesselPartnersHistory>();
}
