/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Text.Json.Nodes;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Infrastructure.Data.Entities.Fss;
using HortoGest.Infrastructure.Data.Entities.Plt;
using HortoGest.Infrastructure.Ownership;
using HortoGest.Platform.Data;

namespace HortoGest.Platform.Admin;

/// <summary>
/// UC-PLT-04 — tabelas de apoio (ADR-PLT-03): países, moedas, câmbios, portos, tipos e categorias, espécies, zonas,
/// impostos e meios de pagamento. Escritas pelo acesso genérico limitado ao modelo, sempre em nome deste serviço.
/// </summary>
[UseCase("UC-PLT-04")]
[Owns(typeof(Country))]
[Owns(typeof(AdminSubdivision))]
[Owns(typeof(Currency))]
[Owns(typeof(ExchangeRate))]
[Owns(typeof(UnitOfMeasure))]
[Owns(typeof(PortType))]
[Owns(typeof(Port))]
[Owns(typeof(IdDocumentType))]
[Owns(typeof(Bank))]
[Owns(typeof(VesselType))]
[Owns(typeof(VesselEngineType))]
[Owns(typeof(FishingGearType))]
[Owns(typeof(VesselStatus))]
[Owns(typeof(VesselEquipmentType))]
[Owns(typeof(CertificateType))]
[Owns(typeof(VesselEventsType))]
[Owns(typeof(EventsTypeInfo))]
[Owns(typeof(EmployeeType))]
[Owns(typeof(EmployeeJobCategory))]
[Owns(typeof(FishFamily))]
[Owns(typeof(Fish))]
[Owns(typeof(FishingArea))]
[Owns(typeof(Boats))]
[Owns(typeof(TaxRate))]
[Owns(typeof(TaxExemptionReason))]
[Owns(typeof(PaymentMethod))]
[Owns(typeof(VesselLifecycle))]
[Owns(typeof(AppRole))]
public sealed class ReferenceDataService(HortoGestDbContext db, GenericRows rows) : OwnerService(db)
{
    public Task<JsonObject> InsertAsync(
        TableCatalog.Table t,
        JsonObject values,
        CancellationToken ct = default
    ) => AsOwnerAsync(() => rows.InsertAsync(t, values, ct));

    public Task<JsonObject?> UpdateAsync(
        TableCatalog.Table t,
        string key,
        JsonObject values,
        int? expectedVersion,
        CancellationToken ct = default
    ) => AsOwnerAsync(() => rows.UpdateAsync(t, key, values, expectedVersion, ct));

    public Task<int> DeleteAsync(
        TableCatalog.Table t,
        string key,
        CancellationToken ct = default
    ) => AsOwnerAsync(() => rows.DeleteAsync(t, key, ct));
}
