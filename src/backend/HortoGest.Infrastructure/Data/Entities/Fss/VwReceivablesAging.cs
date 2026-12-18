/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fss;

public partial class VwReceivablesAging
{
    public Guid? BuyUid { get; set; }

    public string? BuyCode { get; set; }

    public string? BuyFullName { get; set; }

    public decimal? BuyCreditLimit { get; set; }

    public decimal? TotalOpen { get; set; }

    public decimal? NotDue { get; set; }

    public decimal? Overdue130 { get; set; }

    public decimal? Overdue3160 { get; set; }

    public decimal? Overdue6190 { get; set; }

    public decimal? Overdue90Plus { get; set; }

    public decimal? AvailableCredit { get; set; }
}
