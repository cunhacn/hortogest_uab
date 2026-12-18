/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
using HortoGest.Infrastructure.Data;
using HortoGest.Infrastructure.Data.Entities.Core;
using HortoGest.Infrastructure.Data.Entities.Fps;
using HortoGest.Modules.Fps.Contracts;
using HortoGest.Modules.Fps.Services;
using HortoGest.Platform.Admin;
using HortoGest.Platform.Http;
using HortoGest.Platform.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace HortoGest.Modules.Fps.Endpoints;

/// <summary>Entidades (proprietários, sócios, operadores) e pessoal (FPS-RF-003, FPS-RF-004, FPS-RF-010).</summary>
public static class PeopleEndpoints
{
    public static void MapPeople(this IEndpointRouteBuilder app)
    {
        // ------------------------------------------------------------------ entidades
        var c = app.MapApiGroup("/fps/companies", "FPS — Entidades")
            .RequireAuthorization(Policies.FpsRead);
        c.MapGet("/", async (HortoGestDbContext db, string? role) =>
        {
            var q = db.Company.AsNoTracking().Where(x => x.CpyIsActive);
            q = role switch
            {
                "owner" => q.Where(x => x.CompanyOwner != null),
                "partner" => q.Where(x => x.CompanyPartner != null),
                "operator" => q.Where(x => x.CompanyOperator.Any()),
                _ => q,
            };
            return Results.Ok(
                await q.OrderBy(x => x.CpyName)
                    .Select(x => new
                    {
                        id = x.CpyId,
                        partyType = x.CpyPartyType,
                        name = x.CpyName,
                        legalName = x.CpyLegalName,
                        taxId = x.CpyTaxId,
                        country = x.CpyCtrCode,
                        phone = x.CpyPhone,
                        email = x.CpyEmail,
                        city = x.CpyCity,
                        ownerId = x.CompanyOwner != null ? (int?)x.CompanyOwner.CowId : null,
                        partnerId = x.CompanyPartner != null ? (int?)x.CompanyPartner.CppId : null,
                        operatorId = x
                            .CompanyOperator.Where(o => o.CopIsActive)
                            .Select(o => (int?)o.CopId)
                            .FirstOrDefault(),
                    })
                    .ToListAsync()
            );
        });
        c.MapPost("/", async (CompanyInput i, PartyService parties) =>
            {
                // telefone internacional: regra da gravação (CompanyRules)
                var cpy = new Company
                {
                    CpyPartyType = i.PartyType,
                    CpyName = i.Name,
                    CpyLegalName = i.LegalName,
                    CpyTaxId = i.TaxId,
                    CpyCtrCode = i.Country,
                    CpySubCode = i.Subdivision,
                    CpyAddressLine = i.Address,
                    CpyCity = i.City,
                    CpyPhone = i.Phone,
                    CpyEmail = i.Email,
                };
                if (i.AsOwner)
                    cpy.CompanyOwner = new CompanyOwner();
                if (i.AsPartner)
                    cpy.CompanyPartner = new CompanyPartner
                    {
                        CppRepresentativeName = i.RepresentativeName,
                    };
                if (i.AsOperator)
                    cpy.CompanyOperator.Add(
                        new CompanyOperator
                        {
                            CopStartDate = i.OperatorStart
                                ?? DateOnly.FromDateTime(DateTime.UtcNow),
                        }
                    );
                await parties.CreateAsync(cpy);
                return Results.Ok(
                    new
                    {
                        id = cpy.CpyId,
                        ownerId = cpy.CompanyOwner?.CowId,
                        partnerId = cpy.CompanyPartner?.CppId,
                        operatorId = cpy.CompanyOperator.FirstOrDefault()?.CopId,
                    }
                );
            })
            .RequireAuthorization(Policies.FpsWrite);

        // ------------------------------------------------------------------ pessoal
        var e = app.MapApiGroup("/fps/employees", "FPS — Pessoal")
            .RequireAuthorization(Policies.FpsRead);
        e.MapGet("/", async (HortoGestDbContext db, string? status, bool? crewOnly, string? q) =>
        {
            var query = db.Employee.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(x => x.EmpStatus == status);
            if (crewOnly == true)
                query = query.Where(x => x.EmpEjc.EjcIsCrew);
            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(x =>
                    x.EmpFullName.ToLower().Contains(q!.ToLower()) || x.EmpNumber == q
                );
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            return Results.Ok(
                await query
                    .OrderBy(x => x.EmpFullName)
                    .Select(x => new
                    {
                        id = x.EmpId,
                        number = x.EmpNumber,
                        fullName = x.EmpFullName,
                        shortName = x.EmpShortName,
                        status = x.EmpStatus,
                        jobCategoryId = x.EmpEjcId,
                        jobCategory = x.EmpEjc.EjcName,
                        isCrew = x.EmpEjc.EjcIsCrew,
                        canBeMaster = x.EmpEjc.EjcCanBeMaster,
                        employeeType = x.EmpEpt.EptName,
                        phone = x.EmpPhone,
                        seafarerBookExpiry = x.EmpSeafarerBookExpiry,
                        sharePoints = x.EmpSharePoints ?? x.EmpEjc.EjcDefaultSharePoints,
                        currentAbsence = x
                            .EmployeeAbsence.Where(a =>
                                !a.EabIsDeleted && a.EabStartDate <= today && a.EabEndDate >= today
                            )
                            .Select(a => a.EabAbsenceType)
                            .FirstOrDefault(),
                    })
                    .ToListAsync()
            );
        });
        e.MapGet("/{id:int}", async (int id, HortoGestDbContext db, HttpResponse res) =>
        {
            var x = await db.Employee.AsNoTracking().FirstOrDefaultAsync(z => z.EmpId == id);
            if (x is null)
                return Problems.NotFound("Empregado");
            res.Headers.ETag = $"\"{x.EmpRowVersion}\"";
            return Results.Ok(
                new
                {
                    id = x.EmpId,
                    number = x.EmpNumber,
                    fullName = x.EmpFullName,
                    shortName = x.EmpShortName,
                    sex = x.EmpSex,
                    birthDate = x.EmpBirthDate,
                    nationality = x.EmpNationalityCtrCode,
                    idDocumentTypeId = x.EmpIdtId,
                    idDocNo = x.EmpIdDocNo,
                    idDocExpiry = x.EmpIdDocExpiry,
                    taxId = x.EmpTaxId,
                    socialSecurityNo = x.EmpSocialSecurityNo,
                    seafarerBookNo = x.EmpSeafarerBookNo,
                    seafarerBookExpiry = x.EmpSeafarerBookExpiry,
                    phone = x.EmpPhone,
                    email = x.EmpEmail,
                    address = x.EmpAddress,
                    emergencyContact = x.EmpEmergencyContact,
                    employeeTypeId = x.EmpEptId,
                    jobCategoryId = x.EmpEjcId,
                    hireDate = x.EmpHireDate,
                    terminationDate = x.EmpTerminationDate,
                    status = x.EmpStatus,
                    baseSalary = x.EmpBaseSalary,
                    salaryCurrency = x.EmpSalaryCurCode,
                    sharePoints = x.EmpSharePoints,
                    rowVersion = x.EmpRowVersion,
                }
            );
        });
        var ew = e.MapGroup("").RequireAuthorization(Policies.FpsWrite);
        ew.MapPost("/", async (EmployeeInput i, EmployeeService employees) =>
        {
            var x = new Employee();
            Apply(x, i);
            await employees.AddAsync(x);
            return Results.Created($"/api/v1/fps/employees/{x.EmpId}", new { id = x.EmpId });
        });
        ew.MapPut(
            "/{id:int}",
            async (
                int id,
                EmployeeInput i,
                HttpRequest req,
                HortoGestDbContext db,
                EmployeeService employees
            ) =>
            {
                var x = await db.Employee.FindAsync(id);
                if (x is null)
                    return Problems.NotFound("Empregado");
                if (req.IfMatch() is { } ver)
                    db.Entry(x).Property(z => z.EmpRowVersion).OriginalValue = ver;
                Apply(x, i);
                await employees.CommitAsync();
                return Results.Ok(new { id, rowVersion = x.EmpRowVersion });
            }
        );

        e.MapGet("/{id:int}/absences", async (int id, HortoGestDbContext db) =>
            Results.Ok(
                await db
                    .EmployeeAbsence.AsNoTracking()
                    .Where(a => a.EabEmpId == id && !a.EabIsDeleted)
                    .OrderByDescending(a => a.EabStartDate)
                    .Select(a => new
                    {
                        uid = a.EabUid,
                        type = a.EabAbsenceType,
                        startDate = a.EabStartDate,
                        endDate = a.EabEndDate,
                        remarks = a.EabRemarks,
                    })
                    .ToListAsync()
            )
        );
        ew.MapPost("/{id:int}/absences", async (int id, AbsenceInput i, AbsenceService absences) =>
        {
            // período (FPS-RF-010) e aviso das pescas já escaladas (FPL-012): regras da gravação (EmployeeAbsenceRules)
            var (a, warnings) = await absences.AddAsync(id, i);
            return Results.Ok(
                new
                {
                    uid = a.EabUid,
                    warnings = warnings.Select(w => new { ruleId = w.RuleId, message = w.Message }),
                }
            );
        });
        ew.MapDelete(
            "/{id:int}/absences/{uid:guid}",
            async (int id, Guid uid, AbsenceService absences) =>
                await absences.RemoveAsync(id, uid)
                    ? Results.NoContent()
                    : Problems.NotFound("Ausência")
        );

        // FPS-RF-005.c — relatório do pessoal
        e.MapGet(
            "/activity",
            async (HortoGestDbContext db, DateOnly? from, DateOnly? to, int? employeeId) =>
            {
                var q = db.VwCrewActivity.AsNoTracking().AsQueryable();
                if (from is not null)
                    q = q.Where(a => a.Month >= from);
                if (to is not null)
                    q = q.Where(a => a.Month <= to);
                if (employeeId is not null)
                    q = q.Where(a => a.EmpId == employeeId);
                return Results.Ok(
                    await q.OrderBy(a => a.EmpFullName)
                        .ThenBy(a => a.Month)
                        .Select(a => new
                        {
                            employeeId = a.EmpId,
                            fullName = a.EmpFullName,
                            month = a.Month,
                            trips = a.Trips,
                            hoursAtSea = a.HoursAtSea,
                            daysAtSea = a.DaysAtSea,
                        })
                        .ToListAsync()
                );
            }
        );
    }

    private static void Apply(Employee x, EmployeeInput i)
    {
        x.EmpNumber = i.Number;
        x.EmpFullName = i.FullName;
        x.EmpShortName = i.ShortName;
        x.EmpSex = i.Sex;
        x.EmpBirthDate = i.BirthDate;
        x.EmpNationalityCtrCode = i.Nationality;
        x.EmpIdtId = i.IdDocumentTypeId;
        x.EmpIdDocNo = i.IdDocNo;
        x.EmpIdDocExpiry = i.IdDocExpiry;
        x.EmpTaxId = i.TaxId;
        x.EmpSocialSecurityNo = i.SocialSecurityNo;
        x.EmpSeafarerBookNo = i.SeafarerBookNo;
        x.EmpSeafarerBookExpiry = i.SeafarerBookExpiry;
        x.EmpPhone = i.Phone;
        x.EmpEmail = i.Email;
        x.EmpAddress = i.Address;
        x.EmpEmergencyContact = i.EmergencyContact;
        x.EmpEptId = i.EmployeeTypeId;
        x.EmpEjcId = i.JobCategoryId;
        x.EmpHireDate = i.HireDate;
        x.EmpTerminationDate = i.TerminationDate;
        x.EmpStatus = i.Status;
        x.EmpBaseSalary = i.BaseSalary;
        x.EmpSalaryCurCode = i.SalaryCurrency;
        x.EmpSharePoints = i.SharePoints;
    }
}
