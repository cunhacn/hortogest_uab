/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Fps.Contracts;

public sealed record EmployeeInput(
    string Number,
    string FullName,
    string? ShortName,
    short Sex,
    DateOnly? BirthDate,
    string Nationality,
    int? IdDocumentTypeId,
    string? IdDocNo,
    DateOnly? IdDocExpiry,
    string? TaxId,
    string? SocialSecurityNo,
    string? SeafarerBookNo,
    DateOnly? SeafarerBookExpiry,
    string? Phone,
    string? Email,
    string? Address,
    string? EmergencyContact,
    int EmployeeTypeId,
    int JobCategoryId,
    DateOnly HireDate,
    DateOnly? TerminationDate,
    string Status,
    decimal BaseSalary,
    string SalaryCurrency,
    decimal? SharePoints
);
