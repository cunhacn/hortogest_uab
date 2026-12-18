/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fss;

public partial class VwOpenItems
{
    public Guid? SdcUid { get; set; }

    public Guid? BuyUid { get; set; }

    public string? SdcDocumentNo { get; set; }

    public DateOnly? SdcDocumentDate { get; set; }

    public DateOnly? SdcDueDate { get; set; }

    public decimal? SdcGrossTotal { get; set; }

    public decimal? PaidAmount { get; set; }

    public decimal? CreditedAmount { get; set; }

    public decimal? OpenAmount { get; set; }

    public int? DaysOverdue { get; set; }
}
