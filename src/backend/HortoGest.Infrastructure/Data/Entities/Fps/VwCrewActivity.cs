/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

public partial class VwCrewActivity
{
    public int? EmpId { get; set; }

    public string? EmpFullName { get; set; }

    public DateOnly? Month { get; set; }

    public long? Trips { get; set; }

    public decimal? HoursAtSea { get; set; }

    public long? DaysAtSea { get; set; }
}
