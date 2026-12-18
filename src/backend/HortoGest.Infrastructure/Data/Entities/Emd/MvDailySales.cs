/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Emd;

public partial class MvDailySales
{
    public DateOnly? SaleDate { get; set; }

    public int? PrdId { get; set; }

    public decimal? Quantity { get; set; }

    public decimal? NetAmount { get; set; }

    public decimal? CreditNetAmount { get; set; }

    public long? Buyers { get; set; }
}
