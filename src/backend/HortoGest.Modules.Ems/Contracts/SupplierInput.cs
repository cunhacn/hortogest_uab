/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
namespace HortoGest.Modules.Ems.Contracts;

public sealed record SupplierInput(
    string Name,
    string? LegalName,
    string? TaxId,
    char PartyType = 'O',
    string? Phone = null,
    string? Email = null,
    string? Address = null,
    string? City = null,
    int? DefaultCategoryId = null,
    short PaymentTermDays = 0,
    int? BankId = null,
    string? Iban = null,
    bool IsActive = true
);
