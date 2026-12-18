/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using System.Security.Claims;
using HortoGest.Domain.Shared;
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Modules.Fps.Contracts;
using HortoGest.Modules.Fps.Services;
using HortoGest.Platform.Http;
using HortoGest.Platform.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Endpoints;

/// <summary>Gestão das embarcações e do seu ciclo de vida (FPS-RF-001, 004, 007, 008; FPL-001, 005, 016, 017, 019).</summary>
public static class VesselEndpoints
{
    public static void MapVessels(this IEndpointRouteBuilder app)
    {
        var g = app.MapApiGroup("/fps/vessels", "FPS — Embarcações")
            .RequireAuthorization(Policies.FpsRead);
        var w = g.MapGroup("").RequireAuthorization(Policies.FpsWrite);

        g.MapGet("/", async (HortoGestDbContext db, bool? includeInactive) =>
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var q = db.Vessel.AsNoTracking();
            if (includeInactive != true)
                q = q.Where(v => v.VslIsActive);
            return Results.Ok(
                await q.OrderBy(v => v.VslName)
                    .Select(v => new
                    {
                        id = v.VslId,
                        name = v.VslName,
                        registrationNo = v.VslRegistrationNo,
                        imoNo = v.VslImoNo,
                        isActive = v.VslIsActive,
                        type = v.VslVst.VstName,
                        typeCode = v.VslVst.VstIsscfvCode,
                        lengthOverallM = v.VslLengthOverallM,
                        lifecycle = new
                        {
                            id = v.VslVlcId,
                            code = v.VslVlc.VlcCode,
                            name = v.VslVlc.VlcNamePt,
                        },
                        status = new
                        {
                            id = v.StatusView!.VssId,
                            code = v.StatusView.VssCode,
                            name = v.StatusView.VssNamePt,
                            allowsFishing = v.StatusView.VssAllowsFishing,
                        },
                        fishingLicenseValidTo = v
                            .VesselCertificate.Where(c =>
                                c.VceIsActive
                                && c.VceCet.CetCode == "FISHING_LICENSE"
                                && c.VceValidTo >= today
                            )
                            .OrderByDescending(c => c.VceValidTo)
                            .Select(c => (DateOnly?)c.VceValidTo)
                            .FirstOrDefault(),
                        majorityPartner = v
                            .VesselPartners.Where(p => p.VspIsActive)
                            .OrderByDescending(p => p.VspSharePercent)
                            .Select(p => new
                            {
                                name = p.VspCpp.CppCpy.CpyName,
                                percent = p.VspSharePercent,
                            })
                            .FirstOrDefault(),
                        photoAttachmentId = v.VslPhotoAttUid,
                    })
                    .ToListAsync()
            );
        });

        g.MapGet("/{id:int}", async (int id, HortoGestDbContext db, HttpResponse res) =>
        {
            var v = await db
                .Vessel.AsNoTracking()
                .Where(x => x.VslId == id)
                .Select(x => new
                {
                    id = x.VslId,
                    imoNo = x.VslImoNo,
                    name = x.VslName,
                    registrationNo = x.VslRegistrationNo,
                    registryPortId = x.VslRegistryPorId,
                    registryPort = x.VslRegistryPor != null ? x.VslRegistryPor.PorName : null,
                    flagCountry = x.VslFlagCtrCode,
                    callsign = x.VslCallsign,
                    mmsi = x.VslMmsi,
                    vesselTypeId = x.VslVstId,
                    vesselType = x.VslVst.VstName,
                    mainGearId = x.VslMainFgtId,
                    mainGear = x.VslMainFgt != null ? x.VslMainFgt.FgtNamePt : null,
                    hullMaterial = x.VslHullMaterial,
                    lengthOverallM = x.VslLengthOverallM,
                    breadthM = x.VslBreadthM,
                    depthM = x.VslDepthM,
                    grossTonnage = x.VslGrossTonnage,
                    netTonnage = x.VslNetTonnage,
                    yearBuilt = x.VslYearBuilt,
                    builderName = x.VslBuilderName,
                    engineTypeId = x.VslVenId,
                    engineType = x.VslVen.VenName,
                    enginePowerKw = x.VslEnginePowerKw,
                    fishHoldCapacityM3 = x.VslFishHoldCapacityM3,
                    crewCapacity = x.VslCrewCapacity,
                    ownerId = x.VslCowId,
                    owner = x.VslCow.CowCpy.CpyName,
                    operatorId = x.VslCopId,
                    @operator = x.VslCop != null ? x.VslCop.CopCpy.CpyName : null,
                    totalCost = x.VslTotalCost,
                    costCurrency = x.VslCostCurCode,
                    lifecycle = new
                    {
                        id = x.VslVlcId,
                        code = x.VslVlc.VlcCode,
                        name = x.VslVlc.VlcNamePt,
                        seq = x.VslVlc.VlcSeq,
                    },
                    status = new
                    {
                        id = x.StatusView!.VssId,
                        code = x.StatusView.VssCode,
                        name = x.StatusView.VssNamePt,
                        allowsFishing = x.StatusView.VssAllowsFishing,
                    },
                    isActive = x.VslIsActive,
                    rowVersion = x.VslRowVersion,
                    photoAttachmentId = x.VslPhotoAttUid,
                    lastPreventiveMaintenance = x
                        .VesselEvents.Where(e =>
                            e.VseStatus == "DONE"
                            && !e.VseIsDeleted
                            && e.VesselMaintenanceEvent != null
                            && e.VesselMaintenanceEvent.VmeMaintenanceType == "PREVENTIVE"
                        )
                        .Max(e => (DateTime?)e.VseEndAt),
                })
                .FirstOrDefaultAsync();
            if (v is null)
                return Problems.NotFound("Embarcação");
            res.Headers.ETag = $"\"{v.rowVersion}\"";
            return Results.Ok(v);
        });

        w.MapPost("/", async (VesselInput input, VesselService vessels) =>
        {
            // identificação e dimensões (VesselRules); estado inicial da fase: facto do UC-FPS-04 (VesselStatusChangeRules)
            var v = new Vessel();
            Apply(v, input);
            await vessels.CreateAsync(v, input.LifecycleId, input.StatusId);
            return Results.Created(
                $"/api/v1/fps/vessels/{v.VslId}",
                new { id = v.VslId, rowVersion = v.VslRowVersion }
            );
        });

        w.MapPut(
            "/{id:int}",
            async (
                int id,
                VesselInput input,
                HttpRequest req,
                HortoGestDbContext db,
                VesselService vessels
            ) =>
            {
                var v = await db.Vessel.FindAsync(id);
                if (v is null)
                    return Problems.NotFound("Embarcação");
                if (req.IfMatch() is { } ver)
                    db.Entry(v).Property(x => x.VslRowVersion).OriginalValue = ver;
                Apply(v, input);
                await vessels.CommitAsync();
                return Results.Ok(new { id, rowVersion = v.VslRowVersion });
            }
        );

        // FPS-RF-001.c: eliminar só sem pescas nem vendas; caso contrário inativar para auditoria
        w.MapDelete("/{id:int}", async (int id, HortoGestDbContext db, VesselService vessels) =>
        {
            var v = await db.Vessel.FindAsync(id);
            if (v is null)
                return Problems.NotFound("Embarcação");
            return await vessels.DeleteOrDeactivateAsync(v)
                ? Results.Ok(new { deleted = true, deactivated = false })
                : Results.Ok(
                    new
                    {
                        deleted = false,
                        deactivated = true,
                        message = "A embarcação tem pescas, vendas ou histórico associados: foi inativada (FPS-RF-001.c).",
                    }
                );
        });

        // -------------------------------------------------------------------------------- estado e ciclo de vida
        // UC-FPS-04: mudança de estado (estado válido na fase atual: VesselStatusChangeRules; FPL-005 derivado)
        w.MapPost(
            "/{id:int}/status",
            async (
                int id,
                StatusChangeInput input,
                HortoGestDbContext db,
                VesselEventService events
            ) =>
            {
                var v = await db.Vessel.FindAsync(id);
                if (v is null)
                    return Problems.NotFound("Embarcação");
                return Results.Ok(
                    await events.ChangeStatusAsync(v, input.StatusId, input.Reason, input.EventUid)
                );
            }
        );

        w.MapPost(
            "/{id:int}/lifecycle",
            async (
                int id,
                LifecycleChangeInput input,
                HortoGestDbContext db,
                VesselService vessels
            ) =>
            {
                var v = await db.Vessel.FindAsync(id);
                if (v is null)
                    return Problems.NotFound("Embarcação");
                // fase sequencial (FPL-016): VesselRules; primeiro estado da nova fase: UC-FPS-04
                var status = await vessels.ChangeLifecycleAsync(v, input.LifecycleId, input.Reason);
                return Results.Ok(
                    new
                    {
                        lifecycleId = v.VslVlcId,
                        statusId = status,
                        rowVersion = v.VslRowVersion,
                    }
                );
            }
        );

        g.MapGet("/{id:int}/history", async (int id, HortoGestDbContext db) =>
            Results.Ok(
                new
                {
                    status = await db
                        .VesselStatusChange.AsNoTracking()
                        .Where(s => s.VscVslId == id)
                        .OrderByDescending(s => s.VscChangedAt)
                        .Select(s => new
                        {
                            at = s.VscChangedAt,
                            from = s.VscFromVss != null ? s.VscFromVss.VssNamePt : null,
                            to = s.VscToVss.VssNamePt,
                            reason = s.VscReason,
                            eventUid = s.VscVseUid,
                        })
                        .ToListAsync(),
                    lifecycle = await db
                        .VesselLifecycleChange.AsNoTracking()
                        .Where(s => s.VlccVslId == id)
                        .OrderByDescending(s => s.VlccChangedAt)
                        .Select(s => new
                        {
                            at = s.VlccChangedAt,
                            from = s.VlccFromVlc != null ? s.VlccFromVlc.VlcNamePt : null,
                            to = s.VlccToVlc.VlcNamePt,
                            reason = s.VlccReason,
                        })
                        .ToListAsync(),
                }
            )
        );

        // -------------------------------------------------------------------------------- sócios (FPS-RF-004, FPL-008/009/018)
        g.MapGet("/{id:int}/partners", async (int id, HortoGestDbContext db) =>
            Results.Ok(
                new
                {
                    active = await db
                        .VesselPartners.AsNoTracking()
                        .Where(p => p.VspVslId == id && p.VspIsActive)
                        .OrderByDescending(p => p.VspSharePercent)
                        .Select(p => new
                        {
                            id = p.VspId,
                            partnerId = p.VspCppId,
                            name = p.VspCpp.CppCpy.CpyName,
                            partyType = p.VspCpp.CppCpy.CpyPartyType,
                            taxId = p.VspCpp.CppCpy.CpyTaxId,
                            sharePercent = p.VspSharePercent,
                            capitalAmount = p.VspCapitalAmount,
                            capitalCurrency = p.VspCapitalCurCode,
                            startDate = p.VspStartDate,
                        })
                        .ToListAsync(),
                    history = await db
                        .VesselPartnersHistory.AsNoTracking()
                        .Where(h => h.VphVslId == id)
                        .OrderByDescending(h => h.VphId)
                        .Select(h => new
                        {
                            id = h.VphId,
                            partner = h.VphCpp.CppCpy.CpyName,
                            changeType = h.VphChangeType,
                            effectiveDate = h.VphEffectiveDate,
                            oldPercent = h.VphOldPercent,
                            newPercent = h.VphNewPercent,
                            amount = h.VphAmount,
                            currency = h.VphCurCode,
                            remarks = h.VphRemarks,
                        })
                        .ToListAsync(),
                }
            )
        );

        g.MapPut(
                "/{id:int}/partners",
                async (
                    int id,
                    IReadOnlyList<PartnerShareInput> shares,
                    HortoGestDbContext db,
                    VesselPartnerService partners
                ) =>
                {
                    if (!await db.Vessel.AnyAsync(v => v.VslId == id))
                        return Problems.NotFound("Embarcação");
                    await partners.SetSharesAsync(id, shares);
                    return Results.NoContent();
                }
            )
            .RequireAuthorization(Policies.FpsPartners);

        // -------------------------------------------------------------------------------- tanques
        g.MapGet("/{id:int}/tanks", async (int id, HortoGestDbContext db) =>
            Results.Ok(
                await db
                    .VesselTanksDetails.AsNoTracking()
                    .Where(t => t.VtdVslId == id)
                    .OrderBy(t => t.VtdName)
                    .Select(t => new
                    {
                        id = t.VtdId,
                        name = t.VtdName,
                        tankType = t.VtdTankType,
                        preservation = t.VtdPreservation,
                        lengthM = t.VtdLengthM,
                        widthM = t.VtdWidthM,
                        heightM = t.VtdHeightM,
                        volumeM3 = t.VtdVolumeM3,
                        kgPerM3 = t.VtdKgPerM3,
                        isActive = t.VtdIsActive,
                        rowVersion = t.VtdRowVersion,
                    })
                    .ToListAsync()
            )
        );
        w.MapPost(
            "/{id:int}/tanks",
            async (int id, TankInput i, HortoGestDbContext db, VesselService vessels) =>
            {
                var t = new VesselTanksDetails { VtdVslId = id };
                ApplyTank(t, i);
                db.VesselTanksDetails.Add(t);
                await vessels.CommitAsync();
                return Results.Ok(new { id = t.VtdId });
            }
        );
        w.MapPut(
            "/{id:int}/tanks/{tankId:int}",
            async (int id, int tankId, TankInput i, HortoGestDbContext db, VesselService vessels) =>
            {
                var t = await db.VesselTanksDetails.FirstOrDefaultAsync(x =>
                    x.VtdId == tankId && x.VtdVslId == id
                );
                if (t is null)
                    return Problems.NotFound("Tanque");
                ApplyTank(t, i);
                await vessels.CommitAsync();
                return Results.NoContent();
            }
        );

        // -------------------------------------------------------------------------------- equipamentos
        g.MapGet("/{id:int}/equipment", async (int id, HortoGestDbContext db) =>
            Results.Ok(
                await db
                    .VesselEquipment.AsNoTracking()
                    .Where(t => t.VeqVslId == id)
                    .OrderBy(t => t.VeqName)
                    .Select(e => new
                    {
                        id = e.VeqId,
                        equipmentTypeId = e.VeqVqtId,
                        equipmentType = e.VeqVqt.VqtName,
                        category = e.VeqVqt.VqtCategory,
                        gearTypeId = e.VeqFgtId,
                        name = e.VeqName,
                        manufacturer = e.VeqManufacturer,
                        model = e.VeqModel,
                        serialNo = e.VeqSerialNo,
                        installDate = e.VeqInstallDate,
                        totalCost = e.VeqTotalCost,
                        currency = e.VeqCurCode,
                        status = e.VeqStatus,
                        nextInspectionDate = e.VeqNextInspectionDate,
                        remarks = e.VeqRemarks,
                        isActive = e.VeqIsActive,
                    })
                    .ToListAsync()
            )
        );
        w.MapPost(
            "/{id:int}/equipment",
            async (int id, EquipmentInput i, HortoGestDbContext db, VesselService vessels) =>
            {
                var e = new VesselEquipment { VeqVslId = id };
                ApplyEquipment(e, i);
                db.VesselEquipment.Add(e);
                await vessels.CommitAsync();
                return Results.Ok(new { id = e.VeqId });
            }
        );
        w.MapPut(
            "/{id:int}/equipment/{eqId:int}",
            async (
                int id,
                int eqId,
                EquipmentInput i,
                HortoGestDbContext db,
                VesselService vessels
            ) =>
            {
                var e = await db.VesselEquipment.FirstOrDefaultAsync(x =>
                    x.VeqId == eqId && x.VeqVslId == id
                );
                if (e is null)
                    return Problems.NotFound("Equipamento");
                ApplyEquipment(e, i);
                await vessels.CommitAsync();
                return Results.NoContent();
            }
        );

        // -------------------------------------------------------------------------------- licenças e certificados (FPS-RF-007)
        g.MapGet("/{id:int}/certificates", async (int id, HortoGestDbContext db) =>
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            return Results.Ok(
                await db
                    .VesselCertificate.AsNoTracking()
                    .Where(c => c.VceVslId == id)
                    .OrderBy(c => c.VceCet.CetNamePt)
                    .ThenByDescending(c => c.VceValidTo)
                    .Select(c => new
                    {
                        id = c.VceId,
                        typeId = c.VceCetId,
                        typeCode = c.VceCet.CetCode,
                        type = c.VceCet.CetNamePt,
                        requiredForFishing = c.VceCet.CetRequiredForFishing,
                        number = c.VceNumber,
                        issuedBy = c.VceIssuedBy,
                        issueDate = c.VceIssueDate,
                        validFrom = c.VceValidFrom,
                        validTo = c.VceValidTo,
                        authorizedGearId = c.VceAuthorizedFgtId,
                        authorizedArea = c.VceAuthorizedArea,
                        feeAmount = c.VceFeeAmount,
                        feeCurrency = c.VceFeeCurCode,
                        isActive = c.VceIsActive,
                        state = !c.VceIsActive ? "INACTIVE"
                        : c.VceValidTo < today ? "EXPIRED"
                        : c.VceValidTo <= today.AddDays(c.VceCet.CetRenewalLeadDays) ? "RENEWAL_DUE"
                        : "VALID",
                        daysLeft = c.VceValidTo.DayNumber - today.DayNumber,
                    })
                    .ToListAsync()
            );
        });
        w.MapPost(
            "/{id:int}/certificates",
            async (int id, CertificateInput i, CertificateService certificates) =>
            {
                // validade: regra FPS-RF-007 da gravação; o custo da licença gera despesa no EMS (evento)
                var c = new VesselCertificate { VceVslId = id };
                ApplyCert(c, i);
                await certificates.AddAsync(c);
                return Results.Ok(new { id = c.VceId });
            }
        );
        w.MapPut(
            "/{id:int}/certificates/{certId:int}",
            async (
                int id,
                int certId,
                CertificateInput i,
                HortoGestDbContext db,
                CertificateService certificates
            ) =>
            {
                var c = await db.VesselCertificate.FirstOrDefaultAsync(x =>
                    x.VceId == certId && x.VceVslId == id
                );
                if (c is null)
                    return Problems.NotFound("Licença/certificado");
                ApplyCert(c, i);
                await certificates.CommitAsync();
                return Results.NoContent();
            }
        );

        // -------------------------------------------------------------------------------- eventos e manutenções (FPS-RF-001.d, FPS-RF-008)
        g.MapGet("/{id:int}/events", async (int id, HortoGestDbContext db) =>
            Results.Ok(
                await db
                    .VesselEvents.AsNoTracking()
                    .Where(e => e.VseVslId == id && !e.VseIsDeleted)
                    .OrderByDescending(e => e.VseStartAt ?? e.VsePlannedStart ?? e.VseCreatedAt)
                    .Select(e => new
                    {
                        uid = e.VseUid,
                        typeId = e.VseVetId,
                        type = e.VseVet.VetName,
                        category = e.VseVet.VetCategory,
                        lifecycle = e.VseVlc.VlcNamePt,
                        description = e.VseDescription,
                        detailedDescription = e.VseDetailedDescription,
                        isPlanned = e.VseIsPlanned,
                        status = e.VseStatus,
                        plannedStart = e.VsePlannedStart,
                        plannedEnd = e.VsePlannedEnd,
                        startAt = e.VseStartAt,
                        endAt = e.VseEndAt,
                        costImpact = e.VseCostImpact,
                        currency = e.VseCurCode,
                        costClass = e.VseCostClass,
                        fishingUid = e.VseFisUid,
                        extraData = e.VseExtraData,
                        maintenance = e.VesselMaintenanceEvent == null
                            ? null
                            : new
                            {
                                type = e.VesselMaintenanceEvent.VmeMaintenanceType,
                                workOrderNo = e.VesselMaintenanceEvent.VmeWorkOrderNo,
                                engineHours = e.VesselMaintenanceEvent.VmeEngineHours,
                                nextDueDate = e.VesselMaintenanceEvent.VmeNextDueDate,
                                result = e.VesselMaintenanceEvent.VmeResult,
                                supplier = e.VesselMaintenanceEvent.VmeSupplierCpy != null
                                    ? e.VesselMaintenanceEvent.VmeSupplierCpy.CpyName
                                    : null,
                                lines = e
                                    .VesselMaintenanceEvent.VesselMaintenanceEventDetails.Where(l =>
                                        !l.VmedIsDeleted
                                    )
                                    .OrderBy(l => l.VmedLineNo)
                                    .Select(l => new
                                    {
                                        lineNo = l.VmedLineNo,
                                        itemType = l.VmedItemType,
                                        description = l.VmedDescription,
                                        quantity = l.VmedQuantity,
                                        uom = l.VmedUomCode,
                                        unitCost = l.VmedUnitCost,
                                        totalCost = l.VmedTotalCost,
                                        currency = l.VmedCurCode,
                                    })
                                    .ToList(),
                            },
                        rowVersion = e.VseRowVersion,
                    })
                    .ToListAsync()
            )
        );

        g.MapPost(
            "/{id:int}/events",
            async (
                int id,
                EventInput i,
                HortoGestDbContext db,
                VesselEventService events,
                ClaimsPrincipal user
            ) =>
            {
                var v = await db.Vessel.FindAsync(id);
                if (v is null)
                    return Problems.NotFound("Embarcação");
                var isOnboard =
                    !user.IsInRole(Roles.FleetManager) && !user.IsInRole(Roles.Management);
                var type = await db.VesselEventsType.FindAsync(i.TypeId);
                if (type is null)
                    throw new NotFoundException("Tipo de evento inexistente.");
                if (
                    isOnboard
                    && (
                        !user.CanActOnVessel(id, Roles.Master)
                        || type.VetCategory is not ("BREAKDOWN" or "INCIDENT")
                    )
                )
                    return Results.Forbid();
                // dados de manutenção obrigatórios: regra FPS-RF-008 (VesselEventsRules)
                var e = new VesselEvents
                {
                    VseUid = Guid.CreateVersion7(),
                    VseVslId = id,
                    VseVetId = i.TypeId,
                    VseVlcId = v.VslVlcId,
                    VseDescription = i.Description,
                    VseDetailedDescription = i.DetailedDescription,
                    VseIsPlanned = i.IsPlanned,
                    VsePlannedStart = Utc(i.PlannedStart),
                    VsePlannedEnd = Utc(i.PlannedEnd),
                    VseStartAt = Utc(i.StartAt),
                    VseEndAt = Utc(i.EndAt),
                    VseCostImpact = i.CostImpact,
                    VseCurCode = i.Currency,
                    VseCostClass = i.CostClass ?? type.VetDefaultCostClass,
                    VseFisUid = i.FishingUid,
                    VseLatitude = i.Latitude,
                    VseLongitude = i.Longitude,
                    VseExtraData = i.ExtraData,
                    VseStatus =
                        i.EndAt is not null ? "DONE"
                        : i.StartAt is not null ? "IN_PROGRESS"
                        : "PLANNED",
                };
                if (i.Maintenance is { } m)
                {
                    var me = new VesselMaintenanceEvent
                    {
                        VmeVseUid = e.VseUid,
                        VmeMaintenanceType = m.MaintenanceType,
                        VmeSupplierCpyId = m.SupplierCompanyId,
                        VmeLocationPorId = m.LocationPortId,
                        VmeWorkOrderNo = m.WorkOrderNo,
                        VmeEngineHours = m.EngineHours,
                        VmeNextDueDate = m.NextDueDate,
                        VmeNextDueEngineHours = m.NextDueEngineHours,
                        VmeResponsibleEmpId = m.ResponsibleEmployeeId,
                        VmeResult = m.Result,
                        VmeVseU = e,
                    };
                    short n = 1;
                    foreach (var l in m.Lines ?? [])
                        me.VesselMaintenanceEventDetails.Add(
                            new VesselMaintenanceEventDetails
                            {
                                VmedLineNo = n++,
                                VmedItemType = l.ItemType,
                                VmedDescription = l.Description,
                                VmedVeqId = l.EquipmentId,
                                VmedQuantity = l.Quantity,
                                VmedUomCode = l.UomCode,
                                VmedUnitCost = l.UnitCost,
                                VmedTotalCost = Math.Round(l.Quantity * l.UnitCost, 2),
                                VmedCurCode = l.Currency,
                            }
                        );
                    if (me.VesselMaintenanceEventDetails.Count > 0 && i.CostImpact == 0)
                        e.VseCostImpact = me.VesselMaintenanceEventDetails.Sum(x =>
                            x.VmedTotalCost
                        );
                    e.VesselMaintenanceEvent = me;
                }
                await using var tx = await db.Database.BeginTransactionAsync();
                await events.RecordAsync(e, e.VesselMaintenanceEvent);
                // FPL-019: estado implícito no tipo de evento; o CAPEX da construção (FPL-017) é uma regra da gravação
                var statusResult = await events.ApplyEventStatusAsync(e);
                await tx.CommitAsync();
                return Results.Created(
                    $"/api/v1/fps/events/{e.VseUid}",
                    new { uid = e.VseUid, statusChange = statusResult }
                );
            }
        );

        var ev = app.MapApiGroup("/fps/events", "FPS — Eventos")
            .RequireAuthorization(Policies.FpsWrite);
        ev.MapPost(
            "/{uid:guid}/start",
            async (Guid uid, HortoGestDbContext db, VesselEventService events) =>
            {
                var e = await db
                    .VesselEvents.Include(x => x.VseVet)
                    .Include(x => x.VseVsl)
                    .FirstOrDefaultAsync(x => x.VseUid == uid);
                if (e is null)
                    return Problems.NotFound("Evento");
                if (e.VseStatus != "PLANNED")
                    return Problems.Rule(
                        "FPS-RF-001.d",
                        "Só eventos planeados podem ser iniciados."
                    );
                await using var tx = await db.Database.BeginTransactionAsync();
                e.VseStatus = "IN_PROGRESS";
                e.VseStartAt ??= DateTime.UtcNow;
                await events.CommitAsync();
                var st = await events.ApplyEventStatusAsync(e);
                await tx.CommitAsync();
                return Results.Ok(new { status = e.VseStatus, statusChange = st });
            }
        );
        ev.MapPost(
            "/{uid:guid}/complete",
            async (
                Guid uid,
                EventCompleteInput i,
                HortoGestDbContext db,
                VesselEventService events
            ) =>
            {
                var e = await db
                    .VesselEvents.Include(x => x.VseVsl)
                    .Include(x => x.VesselMaintenanceEvent)
                    .FirstOrDefaultAsync(x => x.VseUid == uid);
                if (e is null)
                    return Problems.NotFound("Evento");
                if (e.VseStatus is "DONE" or "CANCELLED")
                    return Problems.Rule("FPS-RF-001.d", "O evento já está fechado.");
                // CAPEX da construção: regra FPL-017 da gravação
                await using var tx = await db.Database.BeginTransactionAsync();
                e.VseStatus = "DONE";
                e.VseStartAt ??= Utc(i.EndAt) ?? DateTime.UtcNow;
                e.VseEndAt = Utc(i.EndAt) ?? DateTime.UtcNow;
                if (i.CostImpact is { } c)
                    e.VseCostImpact = c;
                if (e.VesselMaintenanceEvent is { } m)
                {
                    m.VmeResult = i.Result ?? m.VmeResult ?? "OK";
                    m.VmeNextDueDate = i.NextDueDate ?? m.VmeNextDueDate;
                }
                await events.CompleteAsync(e);
                object? st = null;
                if (i.ReturnToOperational)
                {
                    var operational = await db.VesselStatus.FirstAsync(s =>
                        s.VssCode == "OPERATIONAL"
                    );
                    if (
                        (await FishingFacts.VesselStatusAsync(db, e.VseVslId))?.VssId
                        != operational.VssId
                    )
                        st = await events.ChangeStatusAsync(
                            e.VseVsl,
                            operational.VssId,
                            $"Fim do evento: {e.VseDescription}",
                            e.VseUid
                        );
                }
                await tx.CommitAsync();
                return Results.Ok(new { status = e.VseStatus, statusChange = st });
            }
        );
        ev.MapPost(
            "/{uid:guid}/cancel",
            async (Guid uid, HortoGestDbContext db, VesselEventService events) =>
            {
                var e = await db.VesselEvents.FindAsync(uid);
                if (e is null)
                    return Problems.NotFound("Evento");
                if (e.VseStatus == "DONE")
                    return Problems.Rule(
                        "FPS-RF-001.d",
                        "Um evento concluído não pode ser cancelado."
                    );
                e.VseStatus = "CANCELLED";
                await events.CommitAsync();
                return Results.NoContent();
            }
        );
    }

    internal static DateTime? Utc(DateTime? d) =>
        d is null ? null
        : d.Value.Kind == DateTimeKind.Utc ? d
        : d.Value.ToUniversalTime();

    private static void Apply(Vessel v, VesselInput i)
    {
        v.VslImoNo = string.IsNullOrWhiteSpace(i.ImoNo) ? null : i.ImoNo.Replace("IMO", "").Trim();
        v.VslName = i.Name?.Trim() ?? "";
        v.VslRegistrationNo = i.RegistrationNo?.Trim() ?? "";
        v.VslRegistryPorId = i.RegistryPortId;
        v.VslFlagCtrCode = i.FlagCountry;
        v.VslCallsign = i.Callsign;
        v.VslMmsi = string.IsNullOrWhiteSpace(i.Mmsi) ? null : i.Mmsi;
        v.VslVstId = i.VesselTypeId;
        v.VslMainFgtId = i.MainGearId;
        v.VslHullMaterial = i.HullMaterial;
        v.VslLengthOverallM = i.LengthOverallM;
        v.VslBreadthM = i.BreadthM;
        v.VslDepthM = i.DepthM;
        v.VslGrossTonnage = i.GrossTonnage;
        v.VslNetTonnage = i.NetTonnage;
        v.VslYearBuilt = i.YearBuilt;
        v.VslBuilderName = i.BuilderName;
        v.VslVenId = i.EngineTypeId;
        v.VslEnginePowerKw = i.EnginePowerKw;
        v.VslFishHoldCapacityM3 = i.FishHoldCapacityM3;
        v.VslCrewCapacity = i.CrewCapacity;
        v.VslCowId = i.OwnerId;
        v.VslCopId = i.OperatorId;
        v.VslTotalCost = i.TotalCost;
        v.VslCostCurCode = i.CostCurrency;
    }

    private static void ApplyTank(VesselTanksDetails t, TankInput i)
    {
        t.VtdName = i.Name;
        t.VtdTankType = i.TankType;
        t.VtdPreservation = i.Preservation;
        t.VtdLengthM = i.LengthM;
        t.VtdWidthM = i.WidthM;
        t.VtdHeightM = i.HeightM;
        t.VtdVolumeM3 =
            i.VolumeM3 > 0
                ? i.VolumeM3
                : Math.Round((i.LengthM ?? 0) * (i.WidthM ?? 0) * (i.HeightM ?? 0), 3);
        t.VtdKgPerM3 = i.KgPerM3;
        t.VtdIsActive = i.IsActive;
    }

    private static void ApplyEquipment(VesselEquipment e, EquipmentInput i)
    {
        e.VeqVqtId = i.EquipmentTypeId;
        e.VeqFgtId = i.GearTypeId;
        e.VeqName = i.Name;
        e.VeqManufacturer = i.Manufacturer;
        e.VeqModel = i.Model;
        e.VeqSerialNo = i.SerialNo;
        e.VeqInstallDate = i.InstallDate;
        e.VeqTotalCost = i.TotalCost;
        e.VeqCurCode = i.Currency;
        e.VeqStatus = i.Status;
        e.VeqNextInspectionDate = i.NextInspectionDate;
        e.VeqRemarks = i.Remarks;
        e.VeqIsActive = i.IsActive;
    }

    private static void ApplyCert(VesselCertificate c, CertificateInput i)
    {
        c.VceCetId = i.TypeId;
        c.VceNumber = i.Number;
        c.VceIssuedBy = i.IssuedBy;
        c.VceIssueDate = i.IssueDate;
        c.VceValidFrom = i.ValidFrom;
        c.VceValidTo = i.ValidTo;
        c.VceAuthorizedFgtId = i.AuthorizedGearId;
        c.VceAuthorizedArea = i.AuthorizedArea;
        c.VceFeeAmount = i.FeeAmount;
        c.VceFeeCurCode = i.FeeCurrency;
        c.VceIsActive = i.IsActive;
    }
}
