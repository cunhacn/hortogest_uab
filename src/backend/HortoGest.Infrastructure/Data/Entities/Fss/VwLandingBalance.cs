/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fss;

public partial class VwLandingBalance
{
    public Guid? LndUid { get; set; }

    public string? LndCode { get; set; }

    public DateTime? LndLandedAt { get; set; }

    public int? PrdId { get; set; }

    public decimal? LandedBoxes { get; set; }

    public decimal? SoldBoxes { get; set; }

    public decimal? CrewBoxes { get; set; }

    public decimal? SupportBoatBoxes { get; set; }

    public decimal? OtherBoxes { get; set; }

    public decimal? RemainingBoxes { get; set; }
}
