/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Ems;

public partial class VwExpenseCost
{
    public Guid? ExpUid { get; set; }

    public string? ExpCode { get; set; }

    public string? ExpStatus { get; set; }

    public DateOnly? ExpExpenseDate { get; set; }

    public int? ExpExcId { get; set; }

    public int? ExpCctId { get; set; }

    public int? ExpVslId { get; set; }

    public Guid? ExpFisUid { get; set; }

    public int? ExpCsuId { get; set; }

    public string? ExpCostClass { get; set; }

    public string? ExpCurCode { get; set; }

    public decimal? ExpGrossAmount { get; set; }

    public decimal? ExpAmountAoa { get; set; }

    public decimal? DeductibleVatAoa { get; set; }

    public decimal? CostAoa { get; set; }

    public decimal? PaidAmount { get; set; }
}
