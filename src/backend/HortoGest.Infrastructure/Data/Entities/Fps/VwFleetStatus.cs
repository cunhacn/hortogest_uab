/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Infrastructure.Data.Entities.Fps;

public partial class VwFleetStatus
{
    public int? VslId { get; set; }

    public string? VslName { get; set; }

    public string? VslRegistrationNo { get; set; }

    public string? VssCode { get; set; }

    public string? VssNamePt { get; set; }

    public bool? VssAllowsFishing { get; set; }

    public DateOnly? NextRequiredDocExpiry { get; set; }

    public DateTime? LastPreventiveMaintenance { get; set; }

    public DateOnly? NextMaintenanceDue { get; set; }
}
