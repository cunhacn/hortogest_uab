/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Emd;

public partial class VwTripEconomics
{
    public Guid? FisUid { get; set; }

    public string? FisCode { get; set; }

    public int? FisVslId { get; set; }

    public DateOnly? TripDate { get; set; }

    public decimal? DaysAtSea { get; set; }

    public decimal? RevenueNet { get; set; }

    public decimal? DirectCosts { get; set; }

    public decimal? Margin { get; set; }

    public decimal? MarginPct { get; set; }

    public decimal? EstCatchKg { get; set; }

    public decimal? FuelLitres { get; set; }

    public decimal? CpueKgPerDay { get; set; }
}
